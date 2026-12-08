using Expocentro.Web.Data;
using Expocentro.Web.Models;
using Expocentro.Web.Seguridad;
using Expocentro.Web.Services.Tickets;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Expocentro.Web.Services.Notificaciones;

/// <summary>
/// Avisos por correo de los tickets:
/// - Ticket nuevo → buzón del área (o sus agentes si no tiene buzón).
/// - Asignado → el agente asignado.
/// - Resuelto, en espera, cerrado o cancelado por el área → solicitante.
/// - Reabierto, confirmado o cancelado por el solicitante → agente asignado (o el área).
/// - Comentario público → la otra parte (las notas internas no se avisan).
/// Nunca se avisa a quien hizo la acción, y nunca lanza excepciones:
/// un fallo de correo no debe afectar la operación.
/// </summary>
public class TicketNotificacionService
{
    private const string Seccion = "Tickets";

    private readonly ApplicationDbContext _context;
    private readonly ColaCorreos _cola;
    private readonly NotificacionesOptions _opciones;
    private readonly LinkGenerator _links;
    private readonly IHttpContextAccessor _http;
    private readonly ILogger<TicketNotificacionService> _logger;

    public TicketNotificacionService(
        ApplicationDbContext context,
        ColaCorreos cola,
        IOptions<NotificacionesOptions> opciones,
        LinkGenerator links,
        IHttpContextAccessor http,
        ILogger<TicketNotificacionService> logger)
    {
        _context = context;
        _cola = cola;
        _opciones = opciones.Value;
        _links = links;
        _http = http;
        _logger = logger;
    }

    public Task TicketCreadoAsync(int ticketId) =>
        Ejecutar(ticketId, async t =>
        {
            Encolar(await CorreosAreaAsync(t),
                $"Nuevo ticket {t.Codigo}: {t.Titulo}",
                $"Nuevo ticket para {t.CategoriaTicket.AreaServicio.Nombre}",
                $"{t.SolicitanteUsuario.Nombre} creó un ticket que espera ser atendido.",
                t, t.Descripcion, "Descripción", "Ver ticket");
        });

    public Task TicketAsignadoAsync(int ticketId) =>
        Ejecutar(ticketId, t =>
        {
            Encolar(new[] { t.AsignadoUsuario?.Correo },
                $"Te asignaron el ticket {t.Codigo}: {t.Titulo}",
                "Te asignaron un ticket",
                $"Ahora eres responsable de atender este ticket de {t.SolicitanteUsuario.Nombre}.",
                t, t.Descripcion, "Descripción", "Atender ticket");

            return Task.CompletedTask;
        });

    /// <summary>Cambio de estado hecho por un agente del área.</summary>
    public Task TicketCambioEstadoAsync(int ticketId, string estado, string? comentario) =>
        Ejecutar(ticketId, t =>
        {
            var (titulo, texto, etiqueta) = estado switch
            {
                TicketEstados.Resuelto => ("Tu ticket fue resuelto",
                    "El área marcó tu ticket como resuelto. Entra para confirmar la solución o reabrirlo si algo sigue pendiente.",
                    "Solución"),
                TicketEstados.EnEspera => ("Tu ticket necesita tu respuesta",
                    "El área puso tu ticket en espera. Respóndele desde la app para que continúe.",
                    "Qué se necesita"),
                TicketEstados.Cancelado => ("Tu ticket fue cancelado",
                    "El área canceló tu ticket.",
                    "Motivo"),
                TicketEstados.Cerrado => ("Tu ticket fue cerrado",
                    "El área cerró tu ticket.",
                    "Comentario"),
                _ => (null, null, null)
            };

            // "En proceso" y "Asignado" no se avisan: el solicitante los ve en la app
            if (titulo == null)
                return Task.CompletedTask;

            Encolar(new[] { t.SolicitanteUsuario.Correo },
                $"{titulo}: {t.Codigo} {t.Titulo}",
                titulo, texto!, t, comentario, etiqueta!, "Ver ticket");

            return Task.CompletedTask;
        });

    /// <summary>El solicitante confirmó la solución (cerrado) o reabrió el ticket.</summary>
    public Task TicketConfirmadoAsync(int ticketId, bool resuelto, string? comentario) =>
        Ejecutar(ticketId, async t =>
        {
            if (resuelto)
            {
                Encolar(new[] { t.AsignadoUsuario?.Correo },
                    $"Ticket cerrado {t.Codigo}: {t.Titulo}",
                    "El solicitante confirmó la solución",
                    $"{t.SolicitanteUsuario.Nombre} confirmó que el ticket quedó resuelto. Quedó cerrado.",
                    t, comentario, "Comentario", "Ver ticket");
            }
            else
            {
                Encolar(await CorreosAgenteOAreaAsync(t),
                    $"Ticket reabierto {t.Codigo}: {t.Titulo}",
                    "El solicitante reabrió el ticket",
                    $"{t.SolicitanteUsuario.Nombre} indicó que el problema sigue pendiente.",
                    t, comentario, "Qué sigue pendiente", "Atender ticket");
            }
        });

    public Task TicketCanceladoPorSolicitanteAsync(int ticketId, string? motivo) =>
        Ejecutar(ticketId, async t =>
        {
            Encolar(await CorreosAgenteOAreaAsync(t),
                $"Ticket cancelado {t.Codigo}: {t.Titulo}",
                "El solicitante canceló el ticket",
                $"{t.SolicitanteUsuario.Nombre} canceló el ticket; ya no es necesario atenderlo.",
                t, motivo, "Motivo", "Ver ticket");
        });

    /// <summary>Comentario público: avisa a la otra parte de la conversación.</summary>
    public Task TicketComentarioAsync(int ticketId, string texto, bool delSolicitante) =>
        Ejecutar(ticketId, async t =>
        {
            if (delSolicitante)
            {
                Encolar(await CorreosAgenteOAreaAsync(t),
                    $"Nuevo comentario en {t.Codigo}: {t.Titulo}",
                    "El solicitante comentó",
                    $"{t.SolicitanteUsuario.Nombre} agregó un comentario al ticket.",
                    t, texto, "Comentario", "Responder");
            }
            else
            {
                Encolar(new[] { t.SolicitanteUsuario.Correo },
                    $"Respuesta en tu ticket {t.Codigo}: {t.Titulo}",
                    "El área respondió tu ticket",
                    "Hay un comentario nuevo en tu ticket.",
                    t, texto, "Comentario", "Ver ticket");
            }
        });

    // ============================
    // DESTINATARIOS
    // ============================

    /// <summary>
    /// Limpia la lista de destinatarios: sin vacíos ni repetidos y sin quien
    /// hizo la acción (no tiene sentido avisarle de lo que él mismo hizo).
    /// </summary>
    public static List<string> Destinatarios(IEnumerable<string?> correos, string? correoActor) =>
        correos
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x!.Trim())
            .Where(x => !string.Equals(x, correoActor?.Trim(), StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>Buzón del área; si no tiene, sus agentes activos.</summary>
    private async Task<IEnumerable<string?>> CorreosAreaAsync(Ticket t)
    {
        var area = t.CategoriaTicket.AreaServicio;

        if (!string.IsNullOrWhiteSpace(area.CorreoNotificacion))
            return new[] { area.CorreoNotificacion };

        return await _context.AgentesArea
            .AsNoTracking()
            .Where(x => x.AreaServicioId == area.Id && x.Activo && x.Usuario.Activo)
            .Select(x => x.Usuario.Correo)
            .ToListAsync();
    }

    /// <summary>El agente asignado; si nadie lo ha tomado, el área.</summary>
    private async Task<IEnumerable<string?>> CorreosAgenteOAreaAsync(Ticket t) =>
        t.AsignadoUsuario != null
            ? new[] { t.AsignadoUsuario.Correo }
            : await CorreosAreaAsync(t);

    // ============================
    // AUXILIARES
    // ============================

    private async Task Ejecutar(int ticketId, Func<Ticket, Task> accion)
    {
        try
        {
            var ticket = await _context.Tickets
                .AsNoTracking()
                .Include(x => x.CategoriaTicket).ThenInclude(x => x.AreaServicio)
                .Include(x => x.PrioridadTicket)
                .Include(x => x.EstadoTicket)
                .Include(x => x.SolicitanteUsuario)
                .Include(x => x.AsignadoUsuario)
                .Include(x => x.Departamento)
                .Include(x => x.SolicitudEvento)
                .FirstOrDefaultAsync(x => x.Id == ticketId);

            if (ticket != null)
                await accion(ticket);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo preparar la notificación del ticket {Id}", ticketId);
        }
    }

    private void Encolar(
        IEnumerable<string?> para,
        string asunto,
        string titulo,
        string texto,
        Ticket t,
        string? comentario,
        string etiquetaComentario,
        string textoBoton)
    {
        var destinatarios = Destinatarios(para, CorreoActor());

        if (destinatarios.Count == 0)
        {
            _logger.LogInformation("Correo \"{Asunto}\" sin destinatarios (o solo quien hizo la acción); no se envía.", asunto);
            return;
        }

        var filas = new (string, string?)[]
        {
            ("Ticket", t.Codigo),
            ("Asunto", t.Titulo),
            ("Área", $"{t.CategoriaTicket.AreaServicio.Nombre} · {t.CategoriaTicket.Nombre}"),
            ("Prioridad", t.PrioridadTicket.Nombre),
            ("Estado", t.EstadoTicket.Nombre),
            ("Fecha límite", Fechas.ALocal(t.FechaLimite).ToString("dd/MM/yyyy hh:mm tt")),
            ("Solicitante", $"{t.SolicitanteUsuario.Nombre} · {t.Departamento.Nombre}"),
            ("Atiende", t.AsignadoUsuario?.Nombre ?? "Sin asignar"),
            ("Evento", t.SolicitudEvento == null ? null : $"{t.SolicitudEvento.Codigo} · {t.SolicitudEvento.NombreEvento}")
        };

        _cola.Encolar(new CorreoMensaje(
            destinatarios,
            asunto,
            PlantillaCorreo.Generar(Seccion, titulo, texto, filas, comentario, etiquetaComentario, Enlace(t.Id), textoBoton)));
    }

    private string? CorreoActor()
    {
        var usuario = _http.HttpContext?.User;

        if (usuario?.Identity?.IsAuthenticated != true)
            return null;

        var id = usuario.ObtenerUsuarioId();
        return _context.Usuarios.AsNoTracking().Where(x => x.Id == id).Select(x => x.Correo).FirstOrDefault();
    }

    private string Enlace(int id)
    {
        if (!string.IsNullOrWhiteSpace(_opciones.UrlBase))
            return _opciones.UrlBase.TrimEnd('/') + _links.GetPathByAction("Details", "Tickets", new { id });

        var contexto = _http.HttpContext;

        return contexto != null
            ? _links.GetUriByAction(contexto, "Details", "Tickets", new { id }) ?? "#"
            : "#";
    }
}
