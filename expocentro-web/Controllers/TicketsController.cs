using Expocentro.Web.Data;
using Expocentro.Web.Models;
using Expocentro.Web.Seguridad;
using Expocentro.Web.Services;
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

    public TicketsController(ApplicationDbContext context, TicketService tickets, AuditoriaService auditoria)
    {
        _context = context;
        _tickets = tickets;
        _auditoria = auditoria;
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
        var esAgente = await EsAgenteAsync(ticket.CategoriaTicket.AreaServicioId);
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
        var esInterno = interno && await EsAgenteAsync(ticket.CategoriaTicket.AreaServicioId);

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

        await _context.SaveChangesAsync();

        return Volver(id, mensaje: esInterno ? "Nota interna agregada." : "Comentario agregado.");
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
            && (adjunto.SubidoPorUsuarioId == UsuarioId || await EsAgenteAsync(ticket.CategoriaTicket.AreaServicioId));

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
    // AUXILIARES
    // ============================

    private static readonly System.Linq.Expressions.Expression<Func<Ticket, TicketFila>> Fila = x =>
        new TicketFila(
            x.Id, x.Codigo, x.Titulo,
            x.CategoriaTicket.AreaServicio.Nombre, x.CategoriaTicket.AreaServicio.Icono,
            x.CategoriaTicket.Nombre, x.PrioridadTicket.Nombre, x.EstadoTicket.Nombre,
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

    /// <summary>Agente activo del área o Administrador.</summary>
    private async Task<bool> EsAgenteAsync(int areaId) =>
        User.EsAdministrador()
        || await _context.AgentesArea.AnyAsync(x => x.AreaServicioId == areaId && x.UsuarioId == UsuarioId && x.Activo);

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
