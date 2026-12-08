using Expocentro.Web.Data;
using Expocentro.Web.Models;
using Expocentro.Web.Seguridad;
using Expocentro.Web.Services;
using Expocentro.Web.Services.Notificaciones;
using Expocentro.Web.Services.Tickets;
using Expocentro.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Expocentro.Web.Controllers;

/// <summary>
/// Tickets a las áreas de servicio (TI, Marketing, Servicios Generales…).
/// Cualquier empleado crea tickets y ve los suyos; los agentes de cada área
/// ven los de su área (la bandeja de agentes es la fase 3).
/// </summary>
public class TicketsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly TicketService _tickets;
    private readonly AuditoriaService _auditoria;
    private readonly TicketNotificacionService _avisos;

    public TicketsController(
        ApplicationDbContext context,
        TicketService tickets,
        AuditoriaService auditoria,
        TicketNotificacionService avisos)
    {
        _context = context;
        _tickets = tickets;
        _auditoria = auditoria;
        _avisos = avisos;
    }

    private int UsuarioId => User.ObtenerUsuarioId();

    // ============================
    // MIS TICKETS
    // ============================

    public async Task<IActionResult> Index(string vista = "abiertos")
    {
        var mios = _context.Tickets.Where(x => x.SolicitanteUsuarioId == UsuarioId);

        var conteos = await mios
            .GroupBy(x => x.EstadoTicket.Nombre)
            .Select(g => new { g.Key, Total = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Total);

        var filtrados = vista switch
        {
            "abiertos" => mios.Where(x => TicketEstados.Abiertos.Contains(x.EstadoTicket.Nombre)),
            "resueltos" => mios.Where(x => x.EstadoTicket.Nombre == TicketEstados.Resuelto),
            "cerrados" => mios.Where(x => TicketEstados.Finales.Contains(x.EstadoTicket.Nombre)),
            _ => mios
        };

        var model = new MisTicketsViewModel
        {
            Vista = vista,
            Conteos = conteos,
            Tickets = await filtrados
                .OrderByDescending(x => x.FechaCreacion)
                .Select(Fila)
                .ToListAsync(),
            Areas = await AreasActivas().ToListAsync()
        };

        return View(model);
    }

    // ============================
    // NUEVO TICKET
    // ============================

    [HttpGet]
    public async Task<IActionResult> Create(int? area)
    {
        if (area == null)
            return View("ElegirArea", await AreasActivas().ToListAsync());

        var model = new TicketCreateViewModel { AreaServicioId = area.Value };

        if (!await CargarFormularioAsync(model))
            return NotFound();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(ValidadorArchivos.LimitePeticionBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = ValidadorArchivos.LimitePeticionBytes)]
    public async Task<IActionResult> Create(TicketCreateViewModel model)
    {
        if (!await CargarFormularioAsync(model))
            return NotFound();

        // La categoría debe ser del área elegida y estar activa
        var categoria = await _context.CategoriasTicket
            .FirstOrDefaultAsync(x => x.Id == model.CategoriaTicketId
                && x.AreaServicioId == model.AreaServicioId && x.Activo);

        if (categoria == null)
            ModelState.AddModelError(nameof(model.CategoriaTicketId), "Seleccione una categoría del área.");

        var prioridad = model.Prioridades.FirstOrDefault(x => x.Id == model.PrioridadTicketId);

        if (prioridad == null)
            ModelState.AddModelError(nameof(model.PrioridadTicketId), "Seleccione la prioridad.");

        // Solo eventos que el usuario puede ligar (los mismos de la lista)
        if (model.SolicitudEventoId != null
            && !model.Eventos.Any(x => x.Value == model.SolicitudEventoId.ToString()))
        {
            ModelState.AddModelError(nameof(model.SolicitudEventoId), "Seleccione un evento de la lista.");
        }

        ArchivoSubido? archivo = null;

        if (model.Archivo != null)
        {
            archivo = await ArchivoSubido.LeerAsync(model.Archivo);

            if (!archivo.Validacion.EsValido)
                ModelState.AddModelError(nameof(model.Archivo), archivo.Validacion.Error!);
        }

        if (!ModelState.IsValid)
            return View(model);

        var usuario = await _context.Usuarios.FirstAsync(x => x.Id == UsuarioId);
        var ahora = DateTimeOffset.UtcNow;

        var ticket = new Ticket
        {
            Codigo = await _tickets.SiguienteCodigoAsync(model.Area!.Prefijo, Fechas.Ahora().Year),
            Titulo = model.Titulo.Trim(),
            Descripcion = model.Descripcion.Trim(),
            CategoriaTicketId = categoria!.Id,
            PrioridadTicketId = prioridad!.Id,
            SolicitanteUsuarioId = usuario.Id,
            DepartamentoId = usuario.DepartamentoId,
            SolicitudEventoId = model.SolicitudEventoId,
            FechaCreacion = ahora,
            FechaLimite = ahora.AddHours(prioridad.HorasRespuesta)
        };

        await _tickets.CambiarEstadoAsync(ticket, TicketEstados.Nuevo, usuario.Id, "Ticket creado.");

        if (archivo != null)
        {
            ticket.Adjuntos.Add(NuevoAdjunto(archivo, ahora));
        }

        _context.Tickets.Add(ticket);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException
            { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_Tickets_Codigo" })
        {
            // Otro ticket tomó el mismo correlativo al mismo tiempo: se reintenta una vez
            ticket.Codigo = await _tickets.SiguienteCodigoAsync(model.Area.Prefijo, Fechas.Ahora().Year);
            await _context.SaveChangesAsync();
        }

        // El Id se conoce después de guardar
        _auditoria.Registrar(
            AccionesAuditoria.TicketCrear,
            $"Ticket {TicketService.Ref(ticket)} creado para {model.Area.Nombre}.",
            "Ticket", ticket.Id,
            $"Categoría: {categoria.Nombre} · Prioridad: {prioridad.Nombre}"
            + (archivo != null ? $" · Adjunto: {archivo.Validacion.NombreSeguro}" : ""));

        await _context.SaveChangesAsync();

        await _avisos.TicketCreadoAsync(ticket.Id);

        TempData["Mensaje"] = $"Ticket {ticket.Codigo} creado. El área de {model.Area.Nombre} lo atenderá.";

        return RedirectToAction(nameof(Details), new { id = ticket.Id });
    }

    // ============================
    // DETALLE
    // ============================

    public async Task<IActionResult> Details(int id)
    {
        var visibles = await _tickets.VisiblesAsync(User);

        var ticket = await visibles
            .Include(x => x.CategoriaTicket).ThenInclude(x => x.AreaServicio)
            .Include(x => x.PrioridadTicket)
            .Include(x => x.EstadoTicket)
            .Include(x => x.SolicitanteUsuario)
            .Include(x => x.AsignadoUsuario)
            .Include(x => x.Departamento)
            .Include(x => x.SolicitudEvento)
            .Include(x => x.HistorialEstados).ThenInclude(x => x.EstadoTicket)
            .Include(x => x.HistorialEstados).ThenInclude(x => x.Usuario)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (ticket == null)
            return NotFound();

        var esSolicitante = ticket.SolicitanteUsuarioId == UsuarioId;
        var esAgente = await _tickets.EsAgenteAsync(User, ticket.CategoriaTicket.AreaServicioId);
        var estado = ticket.EstadoTicket.Nombre;
        var abierto = !TicketEstados.EsFinal(estado);

        var model = new TicketDetalleViewModel
        {
            Ticket = ticket,
            EsSolicitante = esSolicitante,
            EsAgente = esAgente,
            UsuarioActualId = UsuarioId,
            PuedeComentar = abierto,
            PuedeCancelar = esSolicitante && TicketEstados.Cancelable(estado),
            PuedeSubir = abierto,

            // El solicitante no ve las notas internas del área
            Comentarios = await _context.ComentariosTicket
                .AsNoTracking()
                .Include(x => x.Usuario)
                .Where(x => x.TicketId == id && (esAgente || !x.EsInterno))
                .OrderBy(x => x.Fecha)
                .ToListAsync(),

            Adjuntos = await _context.AdjuntosTicket
                .AsNoTracking()
                .Where(x => x.TicketId == id)
                .OrderBy(x => x.FechaSubida)
                .Select(x => new AdjuntoResumen(
                    x.Id, x.NombreArchivo, x.TipoContenido, x.TamanoBytes,
                    x.SubidoPorUsuario.Nombre, x.SubidoPorUsuarioId, x.FechaSubida))
                .ToListAsync()
        };

        model.PuedeSubir = model.PuedeSubir && model.Adjuntos.Count < ValidadorArchivos.MaximoPorSolicitud;

        // El solicitante confirma la solución o reabre
        model.PuedeConfirmar = esSolicitante && estado == TicketEstados.Resuelto;

        if (esAgente)
        {
            var areaId = ticket.CategoriaTicket.AreaServicioId;

            model.EsResponsable = await _tickets.EsResponsableAsync(User, areaId);
            model.EstadosSiguientes = TicketEstados.SiguientesParaAgente(estado);
            model.Prioridades = await _context.PrioridadesTicket.AsNoTracking()
                .Where(x => x.Activo).OrderBy(x => x.Orden).ToListAsync();
            model.Agentes = await _context.AgentesArea
                .Where(x => x.AreaServicioId == areaId && x.Activo && x.Usuario.Activo)
                .OrderBy(x => x.Usuario.Nombre)
                .Select(x => new SelectListItem(x.Usuario.Nombre, x.UsuarioId.ToString()))
                .ToListAsync();
        }

        return View(model);
    }

    // ============================
    // COMENTAR
    // ============================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Comentar(int id, string? texto, bool interno = false)
    {
        var ticket = await TicketVisibleAsync(id);

        if (ticket == null)
            return NotFound();

        if (TicketEstados.EsFinal(ticket.EstadoTicket.Nombre))
            return Volver(id, error: "El ticket está cerrado; ya no acepta comentarios.");

        texto = texto?.Trim();

        if (string.IsNullOrEmpty(texto))
            return Volver(id, error: "Escriba un comentario.");

        if (texto.Length > 4000)
            return Volver(id, error: "El comentario no puede pasar de 4000 caracteres.");

        // Solo los agentes del área pueden dejar notas internas
        var esInterno = interno && await _tickets.EsAgenteAsync(User, ticket.CategoriaTicket.AreaServicioId);

        _context.ComentariosTicket.Add(new ComentarioTicket
        {
            TicketId = ticket.Id,
            UsuarioId = UsuarioId,
            Texto = texto,
            EsInterno = esInterno,
            Fecha = DateTimeOffset.UtcNow
        });

        _auditoria.Registrar(
            AccionesAuditoria.TicketComentar,
            $"{(esInterno ? "Nota interna" : "Comentario")} en el ticket {TicketService.Ref(ticket)}.",
            "Ticket", ticket.Id);

        // "En espera" aguarda al solicitante: al responder, el ticket vuelve a trabajarse
        var reactivado = ticket.SolicitanteUsuarioId == UsuarioId
            && ticket.EstadoTicket.Nombre == TicketEstados.EnEspera;

        if (reactivado)
        {
            await _tickets.CambiarEstadoAsync(ticket, TicketEstados.EnProceso, UsuarioId, "El solicitante respondió.");
        }

        await _context.SaveChangesAsync();

        // Las notas internas no se avisan: el solicitante no debe enterarse de ellas
        if (!esInterno)
            await _avisos.TicketComentarioAsync(ticket.Id, texto, delSolicitante: ticket.SolicitanteUsuarioId == UsuarioId);

        return Volver(id, mensaje: esInterno ? "Nota interna agregada."
            : reactivado ? "Comentario agregado. El ticket volvió a En proceso." : "Comentario agregado.");
    }

    // ============================
    // CANCELAR (solicitante)
    // ============================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancelar(int id, string? motivo)
    {
        var ticket = await _context.Tickets
            .Include(x => x.EstadoTicket)
            .FirstOrDefaultAsync(x => x.Id == id && x.SolicitanteUsuarioId == UsuarioId);

        if (ticket == null)
            return NotFound();

        if (!TicketEstados.Cancelable(ticket.EstadoTicket.Nombre))
            return Volver(id, error: "Este ticket ya no puede cancelarse.");

        var estadoAnterior = ticket.EstadoTicket.Nombre;
        motivo = string.IsNullOrWhiteSpace(motivo) ? null : motivo.Trim()[..Math.Min(500, motivo.Trim().Length)];

        await _tickets.CambiarEstadoAsync(ticket, TicketEstados.Cancelado, UsuarioId,
            motivo ?? "Cancelado por el solicitante.");

        _auditoria.Registrar(
            AccionesAuditoria.TicketCancelar,
            $"Ticket {TicketService.Ref(ticket)} cancelado por el solicitante (estaba {estadoAnterior}).",
            "Ticket", ticket.Id,
            motivo == null ? null : $"Motivo: {motivo}");

        await _context.SaveChangesAsync();

        await _avisos.TicketCanceladoPorSolicitanteAsync(ticket.Id, motivo);

        return Volver(id, mensaje: "El ticket fue cancelado.");
    }

    // ============================
    // ADJUNTOS
    // ============================

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(ValidadorArchivos.LimitePeticionBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = ValidadorArchivos.LimitePeticionBytes)]
    public async Task<IActionResult> SubirAdjunto(int id, IFormFile? archivo)
    {
        var ticket = await TicketVisibleAsync(id);

        if (ticket == null)
            return NotFound();

        if (TicketEstados.EsFinal(ticket.EstadoTicket.Nombre))
            return Volver(id, error: "El ticket está cerrado; ya no acepta archivos.");

        if (archivo == null)
            return Volver(id, error: "Seleccione un archivo.");

        if (await _context.AdjuntosTicket.CountAsync(x => x.TicketId == id) >= ValidadorArchivos.MaximoPorSolicitud)
            return Volver(id, error: $"El ticket ya tiene el máximo de {ValidadorArchivos.MaximoPorSolicitud} archivos.");

        var leido = await ArchivoSubido.LeerAsync(archivo);

        if (!leido.Validacion.EsValido)
            return Volver(id, error: leido.Validacion.Error);

        if (await _context.AdjuntosTicket.AnyAsync(x => x.TicketId == id && x.HashSha256 == leido.HashSha256))
            return Volver(id, error: "Ese archivo ya está adjunto al ticket.");

        var adjunto = NuevoAdjunto(leido, DateTimeOffset.UtcNow);
        adjunto.TicketId = id;
        _context.AdjuntosTicket.Add(adjunto);

        _auditoria.Registrar(
            AccionesAuditoria.TicketAdjuntoSubir,
            $"Archivo «{adjunto.NombreArchivo}» adjuntado al ticket {TicketService.Ref(ticket)}.",
            "Ticket", ticket.Id,
            $"Tipo: {adjunto.TipoContenido} · Tamaño: {adjunto.TamanoBytes / 1024.0:0.#} KB · SHA-256: {adjunto.HashSha256[..12]}…");

        await _context.SaveChangesAsync();

        return Volver(id, mensaje: $"Archivo «{adjunto.NombreArchivo}» adjuntado.");
    }

    [HttpGet]
    public async Task<IActionResult> DescargarAdjunto(int id)
    {
        var visibles = await _tickets.VisiblesAsync(User);

        // Mismo 404 si no existe o si el ticket no es visible para el usuario
        var adjunto = await _context.AdjuntosTicket
            .AsNoTracking()
            .Where(x => x.Id == id && visibles.Any(t => t.Id == x.TicketId))
            .Select(x => new { x.NombreArchivo, x.TipoContenido, x.Contenido })
            .FirstOrDefaultAsync();

        if (adjunto == null)
            return NotFound();

        return File(adjunto.Contenido, adjunto.TipoContenido, adjunto.NombreArchivo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarAdjunto(int id)
    {
        var adjunto = await _context.AdjuntosTicket
            .Include(x => x.Ticket).ThenInclude(x => x.EstadoTicket)
            .Include(x => x.Ticket).ThenInclude(x => x.CategoriaTicket)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (adjunto == null || await TicketVisibleAsync(adjunto.TicketId) == null)
            return NotFound();

        var ticket = adjunto.Ticket;
        var puede = !TicketEstados.EsFinal(ticket.EstadoTicket.Nombre)
            && (adjunto.SubidoPorUsuarioId == UsuarioId || await _tickets.EsAgenteAsync(User, ticket.CategoriaTicket.AreaServicioId));

        if (!puede)
            return Volver(ticket.Id, error: "No puede eliminar este archivo.");

        _context.AdjuntosTicket.Remove(adjunto);

        _auditoria.Registrar(
            AccionesAuditoria.TicketAdjuntoEliminar,
            $"Archivo «{adjunto.NombreArchivo}» eliminado del ticket {TicketService.Ref(ticket)}.",
            "Ticket", ticket.Id);

        await _context.SaveChangesAsync();

        return Volver(ticket.Id, mensaje: $"Archivo «{adjunto.NombreArchivo}» eliminado.");
    }

    // ============================
    // BANDEJA DE AGENTES
    // ============================

    public async Task<IActionResult> Bandeja(string vista = "sin-asignar", int? area = null, string? texto = null)
    {
        var esAdmin = User.EsAdministrador();
        var misAreas = await _tickets.AreasDelAgenteAsync(UsuarioId);

        if (!esAdmin && misAreas.Count == 0)
            return Forbid();

        var areas = await AreasActivas()
            .Where(x => esAdmin || misAreas.Contains(x.Id))
            .ToListAsync();

        // Un área que no atiende se ignora (no se usa para ver tickets ajenos)
        if (area != null && !areas.Any(x => x.Id == area))
            area = null;

        var idsAreas = area != null ? new List<int> { area.Value } : areas.Select(x => x.Id).ToList();

        var base_ = _context.Tickets.Where(x => idsAreas.Contains(x.CategoriaTicket.AreaServicioId));

        if (!string.IsNullOrWhiteSpace(texto))
        {
            var patron = $"%{texto.Trim()}%";
            base_ = base_.Where(x =>
                EF.Functions.ILike(x.Codigo, patron)
                || EF.Functions.ILike(x.Titulo, patron)
                || EF.Functions.ILike(x.SolicitanteUsuario.Nombre, patron));
        }

        var ahora = DateTimeOffset.UtcNow;

        IQueryable<Ticket> Filtrar(string v) => v switch
        {
            "sin-asignar" => base_.Where(x => x.AsignadoUsuarioId == null && TicketEstados.Abiertos.Contains(x.EstadoTicket.Nombre)),
            "mios" => base_.Where(x => x.AsignadoUsuarioId == UsuarioId && TicketEstados.Abiertos.Contains(x.EstadoTicket.Nombre)),
            "abiertos" => base_.Where(x => TicketEstados.Abiertos.Contains(x.EstadoTicket.Nombre)),
            "vencidos" => base_.Where(x => TicketEstados.Abiertos.Contains(x.EstadoTicket.Nombre) && x.FechaLimite < ahora),
            "resueltos" => base_.Where(x => x.EstadoTicket.Nombre == TicketEstados.Resuelto),
            "cerrados" => base_.Where(x => TicketEstados.Finales.Contains(x.EstadoTicket.Nombre)),
            _ => base_.Where(x => false)
        };

        if (!BandejaTicketsViewModel.Vistas.Any(x => x.Clave == vista))
            vista = "sin-asignar";

        var conteos = new Dictionary<string, int>();
        foreach (var (clave, _) in BandejaTicketsViewModel.Vistas)
            conteos[clave] = await Filtrar(clave).CountAsync();

        var filtrados = Filtrar(vista);

        // Pendientes: primero lo que vence antes; cerrados: lo más reciente
        filtrados = vista is "resueltos" or "cerrados"
            ? filtrados.OrderByDescending(x => x.FechaCreacion)
            : filtrados.OrderBy(x => x.FechaLimite);

        var model = new BandejaTicketsViewModel
        {
            Vista = vista,
            AreaId = area,
            Texto = texto,
            Areas = areas,
            Conteos = conteos,
            Tickets = await filtrados.Select(Fila).Take(200).ToListAsync()
        };

        return View(model);
    }

    // ============================
    // GESTIÓN (agentes del área)
    // ============================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Asignar(int id, int usuarioId)
    {
        var ticket = await TicketVisibleAsync(id);

        if (ticket == null)
            return NotFound();

        var areaId = ticket.CategoriaTicket.AreaServicioId;

        if (!await _tickets.EsAgenteAsync(User, areaId))
            return NotFound();

        if (TicketEstados.EsFinal(ticket.EstadoTicket.Nombre))
            return Volver(id, error: "El ticket está cerrado.");

        var esResponsable = await _tickets.EsResponsableAsync(User, areaId);

        if (!TicketService.PuedeAsignar(esResponsable, ticket.AsignadoUsuarioId, UsuarioId, usuarioId))
            return Volver(id, error: "Solo el responsable del área puede asignar o reasignar a otra persona.");

        // Solo se asigna a agentes activos del área
        var destino = await _context.AgentesArea
            .Where(x => x.AreaServicioId == areaId && x.UsuarioId == usuarioId && x.Activo && x.Usuario.Activo)
            .Select(x => x.Usuario)
            .FirstOrDefaultAsync();

        if (destino == null)
            return Volver(id, error: "La persona elegida no es agente activo del área.");

        if (ticket.AsignadoUsuarioId == destino.Id)
            return Volver(id, error: $"El ticket ya está asignado a {destino.Nombre}.");

        var anterior = ticket.AsignadoUsuarioId == null
            ? null
            : await _context.Usuarios.Where(x => x.Id == ticket.AsignadoUsuarioId).Select(x => x.Nombre).FirstAsync();

        ticket.AsignadoUsuarioId = destino.Id;

        if (ticket.EstadoTicket.Nombre == TicketEstados.Nuevo)
        {
            await _tickets.CambiarEstadoAsync(ticket, TicketEstados.Asignado, UsuarioId, $"Asignado a {destino.Nombre}.");
        }

        _auditoria.Registrar(
            AccionesAuditoria.TicketAsignar,
            $"Ticket {TicketService.Ref(ticket)} asignado a {destino.Nombre}.",
            "Ticket", ticket.Id,
            anterior == null ? null : $"Antes: {anterior}");

        await _context.SaveChangesAsync();

        await _avisos.TicketAsignadoAsync(ticket.Id);

        return Volver(id, mensaje: destino.Id == UsuarioId ? "Tomaste el ticket." : $"Ticket asignado a {destino.Nombre}.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(int id, string estado, string? comentario)
    {
        var ticket = await TicketVisibleAsync(id);

        if (ticket == null || !await _tickets.EsAgenteAsync(User, ticket.CategoriaTicket.AreaServicioId))
            return NotFound();

        var actual = ticket.EstadoTicket.Nombre;

        if (!TicketEstados.SiguientesParaAgente(actual).Contains(estado))
            return Volver(id, error: $"Un ticket {actual.ToLower()} no puede pasar a {estado.ToLower()}.");

        comentario = Recortar(comentario, 500);

        if (TicketEstados.RequiereComentario(estado) && comentario == null)
        {
            return Volver(id, error: estado switch
            {
                TicketEstados.Resuelto => "Describa la solución para el solicitante.",
                TicketEstados.EnEspera => "Indique qué información o qué se está esperando.",
                _ => "Indique el motivo de la cancelación."
            });
        }

        // Quien trabaja un ticket sin asignar se lo queda
        if (ticket.AsignadoUsuarioId == null && estado != TicketEstados.Cancelado)
            ticket.AsignadoUsuarioId = UsuarioId;

        await _tickets.CambiarEstadoAsync(ticket, estado, UsuarioId, comentario);

        _auditoria.Registrar(
            AccionesAuditoria.TicketEstado,
            $"Ticket {TicketService.Ref(ticket)}: {actual} → {estado}.",
            "Ticket", ticket.Id,
            comentario);

        await _context.SaveChangesAsync();

        await _avisos.TicketCambioEstadoAsync(ticket.Id, estado, comentario);

        return Volver(id, mensaje: $"El ticket pasó a {estado}.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarPrioridad(int id, int prioridadId)
    {
        var ticket = await TicketVisibleAsync(id);

        if (ticket == null || !await _tickets.EsAgenteAsync(User, ticket.CategoriaTicket.AreaServicioId))
            return NotFound();

        if (TicketEstados.EsFinal(ticket.EstadoTicket.Nombre))
            return Volver(id, error: "El ticket está cerrado.");

        var nueva = await _context.PrioridadesTicket.FirstOrDefaultAsync(x => x.Id == prioridadId && x.Activo);

        if (nueva == null || nueva.Id == ticket.PrioridadTicketId)
            return Volver(id, error: "Seleccione una prioridad distinta.");

        var anterior = await _context.PrioridadesTicket.Where(x => x.Id == ticket.PrioridadTicketId).Select(x => x.Nombre).FirstAsync();

        // La fecha límite se recalcula desde la creación con el nuevo tiempo de respuesta
        ticket.PrioridadTicketId = nueva.Id;
        ticket.FechaLimite = ticket.FechaCreacion.AddHours(nueva.HorasRespuesta);

        _auditoria.Registrar(
            AccionesAuditoria.TicketPrioridad,
            $"Ticket {TicketService.Ref(ticket)}: prioridad {anterior} → {nueva.Nombre}.",
            "Ticket", ticket.Id);

        await _context.SaveChangesAsync();

        return Volver(id, mensaje: $"Prioridad cambiada a {nueva.Nombre}.");
    }

    // ============================
    // CONFIRMAR O REABRIR (solicitante)
    // ============================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirmar(int id, bool resuelto, string? comentario)
    {
        var ticket = await _context.Tickets
            .Include(x => x.EstadoTicket)
            .FirstOrDefaultAsync(x => x.Id == id && x.SolicitanteUsuarioId == UsuarioId);

        if (ticket == null)
            return NotFound();

        if (ticket.EstadoTicket.Nombre != TicketEstados.Resuelto)
            return Volver(id, error: "El ticket no está marcado como resuelto.");

        comentario = Recortar(comentario, 500);

        if (!resuelto && comentario == null)
            return Volver(id, error: "Cuéntele al área qué sigue pendiente.");

        var nuevo = resuelto ? TicketEstados.Cerrado : TicketEstados.EnProceso;

        await _tickets.CambiarEstadoAsync(ticket, nuevo, UsuarioId,
            comentario ?? (resuelto ? "El solicitante confirmó la solución." : null));

        _auditoria.Registrar(
            AccionesAuditoria.TicketEstado,
            $"Ticket {TicketService.Ref(ticket)}: {(resuelto ? "solución confirmada por el solicitante" : "reabierto por el solicitante")}.",
            "Ticket", ticket.Id,
            comentario);

        await _context.SaveChangesAsync();

        await _avisos.TicketConfirmadoAsync(ticket.Id, resuelto, comentario);

        return Volver(id, mensaje: resuelto ? "¡Gracias! El ticket quedó cerrado." : "El ticket se reabrió y volvió al área.");
    }

    // ============================
    // AUXILIARES
    // ============================

    private static string? Recortar(string? texto, int largo)
    {
        texto = texto?.Trim();
        return string.IsNullOrEmpty(texto) ? null : texto[..Math.Min(largo, texto.Length)];
    }

    private static readonly System.Linq.Expressions.Expression<Func<Ticket, TicketFila>> Fila = x =>
        new TicketFila(
            x.Id, x.Codigo, x.Titulo,
            x.CategoriaTicket.AreaServicio.Nombre, x.CategoriaTicket.AreaServicio.Icono,
            x.CategoriaTicket.Nombre, x.SolicitanteUsuario.Nombre, x.PrioridadTicket.Nombre, x.EstadoTicket.Nombre,
            x.AsignadoUsuario != null ? x.AsignadoUsuario.Nombre : null,
            x.FechaCreacion, x.FechaLimite);

    private IQueryable<AreaServicio> AreasActivas() =>
        _context.AreasServicio.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.Id);

    /// <summary>Ticket visible para el usuario, con estado y categoría (o null).</summary>
    private async Task<Ticket?> TicketVisibleAsync(int id)
    {
        var visibles = await _tickets.VisiblesAsync(User);

        return await visibles
            .Include(x => x.EstadoTicket)
            .Include(x => x.CategoriaTicket)
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    private AdjuntoTicket NuevoAdjunto(ArchivoSubido archivo, DateTimeOffset fecha) => new()
    {
        NombreArchivo = archivo.Validacion.NombreSeguro!,
        TipoContenido = archivo.Validacion.TipoContenido!,
        TamanoBytes = archivo.Contenido.LongLength,
        Contenido = archivo.Contenido,
        HashSha256 = archivo.HashSha256,
        SubidoPorUsuarioId = UsuarioId,
        FechaSubida = fecha
    };

    /// <summary>
    /// Carga el área, sus categorías, las prioridades y los eventos que el
    /// usuario puede ligar. Devuelve false si el área no existe o está inactiva.
    /// </summary>
    private async Task<bool> CargarFormularioAsync(TicketCreateViewModel model)
    {
        model.Area = await AreasActivas().FirstOrDefaultAsync(x => x.Id == model.AreaServicioId);

        if (model.Area == null)
            return false;

        model.Categorias = await _context.CategoriasTicket
            .Where(x => x.AreaServicioId == model.AreaServicioId && x.Activo)
            .OrderBy(x => x.Nombre == "Otro").ThenBy(x => x.Nombre)
            .Select(x => new SelectListItem(x.Nombre, x.Id.ToString()))
            .ToListAsync();

        model.Prioridades = await _context.PrioridadesTicket
            .AsNoTracking()
            .Where(x => x.Activo)
            .OrderBy(x => x.Orden)
            .ToListAsync();

        // Eventos propios vigentes; Coordinación puede ligar cualquier evento aprobado
        var desde = Fechas.Ahora().Date.AddDays(-7);
        var esCoordinador = User.EsCoordinador();

        var eventos = await _context.SolicitudesEvento
            .Where(x => x.FechaHoraFin >= desde
                && x.Estado.Nombre != Estados.Cancelada && x.Estado.Nombre != Estados.Rechazada
                && (x.SolicitanteUsuarioId == UsuarioId || (esCoordinador && x.Estado.Nombre == Estados.Aprobada)))
            .OrderBy(x => x.FechaHoraInicio)
            .Select(x => new { x.Id, x.Codigo, x.NombreEvento, x.FechaHoraInicio })
            .Take(100)
            .ToListAsync();

        model.Eventos = eventos
            .Select(x => new SelectListItem(
                $"{x.Codigo} · {x.NombreEvento} ({x.FechaHoraInicio:dd/MM/yyyy})", x.Id.ToString()))
            .ToList();

        return true;
    }

    private IActionResult Volver(int id, string? mensaje = null, string? error = null)
    {
        if (mensaje != null) TempData["Mensaje"] = mensaje;
        if (error != null) TempData["Error"] = error;

        return RedirectToAction(nameof(Details), new { id });
    }
}
