namespace Expocentro.Web.Models;

/// <summary>
/// Solicitud de servicio a un área (TI, Marketing, Servicios Generales).
/// Es independiente de los eventos, pero puede ligarse a uno.
/// </summary>
public class Ticket
{
    public int Id { get; set; }

    /// <summary>Código visible: prefijo del área, año y correlativo (TI-2026-0001).</summary>
    public string Codigo { get; set; } = string.Empty;

    public string Titulo { get; set; } = string.Empty;

    public string Descripcion { get; set; } = string.Empty;

    public int CategoriaTicketId { get; set; }

    public CategoriaTicket CategoriaTicket { get; set; } = null!;

    public int PrioridadTicketId { get; set; }

    public PrioridadTicket PrioridadTicket { get; set; } = null!;

    public int EstadoTicketId { get; set; }

    public EstadoTicket EstadoTicket { get; set; } = null!;

    public int SolicitanteUsuarioId { get; set; }

    public Usuario SolicitanteUsuario { get; set; } = null!;

    /// <summary>Departamento del solicitante al crear el ticket.</summary>
    public int DepartamentoId { get; set; }

    public Departamento Departamento { get; set; } = null!;

    /// <summary>Agente del área que lo atiende; null = sin asignar.</summary>
    public int? AsignadoUsuarioId { get; set; }

    public Usuario? AsignadoUsuario { get; set; }

    /// <summary>Evento relacionado (opcional), p. ej. "arte para el evento X".</summary>
    public int? SolicitudEventoId { get; set; }

    public SolicitudEvento? SolicitudEvento { get; set; }

    public DateTimeOffset FechaCreacion { get; set; }

    /// <summary>Fecha de creación + horas de respuesta de la prioridad.</summary>
    public DateTimeOffset FechaLimite { get; set; }

    public DateTimeOffset? FechaResolucion { get; set; }

    public DateTimeOffset? FechaCierre { get; set; }

    public ICollection<ComentarioTicket> Comentarios { get; set; } = new List<ComentarioTicket>();

    public ICollection<HistorialEstadoTicket> HistorialEstados { get; set; } = new List<HistorialEstadoTicket>();

    public ICollection<AdjuntoTicket> Adjuntos { get; set; } = new List<AdjuntoTicket>();
}
