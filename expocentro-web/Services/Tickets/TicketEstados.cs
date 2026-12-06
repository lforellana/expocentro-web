namespace Expocentro.Web.Services.Tickets;

/// <summary>
/// Nombres de los estados y prioridades de tickets (deben coincidir con
/// las tablas EstadosTicket y PrioridadesTicket) y su presentación.
/// </summary>
public static class TicketEstados
{
    public const string Nuevo = "Nuevo";
    public const string Asignado = "Asignado";
    public const string EnProceso = "En proceso";
    public const string EnEspera = "En espera";
    public const string Resuelto = "Resuelto";
    public const string Cerrado = "Cerrado";
    public const string Cancelado = "Cancelado";

    /// <summary>Estados en que el ticket sigue pendiente de atención.</summary>
    public static readonly string[] Abiertos = { Nuevo, Asignado, EnProceso, EnEspera };

    /// <summary>Estados finales: el ticket ya no cambia ni acepta comentarios.</summary>
    public static readonly string[] Finales = { Cerrado, Cancelado };

    /// <summary>El solicitante puede cancelar mientras nadie lo haya resuelto.</summary>
    public static bool Cancelable(string estado) => Abiertos.Contains(estado);

    public static bool EsFinal(string estado) => Finales.Contains(estado);

    /// <summary>
    /// Estados a los que un agente del área puede pasar el ticket.
    /// "Asignado" no aparece: se llega asignando a alguien.
    /// </summary>
    public static IReadOnlyList<string> SiguientesParaAgente(string estado) => estado switch
    {
        Nuevo or Asignado => new[] { EnProceso, EnEspera, Resuelto, Cancelado },
        EnProceso => new[] { EnEspera, Resuelto, Cancelado },
        EnEspera => new[] { EnProceso, Resuelto, Cancelado },
        Resuelto => new[] { Cerrado, EnProceso },
        _ => Array.Empty<string>()
    };

    /// <summary>Estados que requieren explicar el cambio (solución, motivo o qué falta).</summary>
    public static bool RequiereComentario(string nuevoEstado) =>
        nuevoEstado is Resuelto or Cancelado or EnEspera;

    /// <summary>Texto del botón o de la opción para pasar a ese estado.</summary>
    public static string Accion(string nuevoEstado) => nuevoEstado switch
    {
        EnProceso => "Trabajar en el ticket",
        EnEspera => "Poner en espera",
        Resuelto => "Marcar como resuelto",
        Cerrado => "Cerrar",
        Cancelado => "Cancelar ticket",
        _ => nuevoEstado
    };

    public static string ClaseBadge(string estado) => estado switch
    {
        Nuevo => "estado-enviada",
        Asignado or EnProceso => "estado-revision",
        EnEspera => "estado-borrador",
        Resuelto or Cerrado => "estado-aprobada",
        Cancelado => "estado-cancelada",
        _ => "estado-borrador"
    };

    public static string Icono(string estado) => estado switch
    {
        Nuevo => "bi-inbox",
        Asignado => "bi-person-check",
        EnProceso => "bi-gear",
        EnEspera => "bi-pause-circle",
        Resuelto => "bi-check-circle",
        Cerrado => "bi-lock",
        Cancelado => "bi-slash-circle",
        _ => "bi-circle"
    };

    public static string ClasePrioridad(string prioridad) => prioridad switch
    {
        "Baja" => "bg-soft-secondary",
        "Media" => "bg-soft-primary",
        "Alta" => "bg-soft-warning",
        "Urgente" => "bg-soft-danger",
        _ => "bg-soft-secondary"
    };
}
