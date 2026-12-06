namespace Expocentro.Web.Models;

/// <summary>Cada cambio de estado de un ticket, con quién y cuándo.</summary>
public class HistorialEstadoTicket
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    public Ticket Ticket { get; set; } = null!;

    public int EstadoTicketId { get; set; }

    public EstadoTicket EstadoTicket { get; set; } = null!;

    public int UsuarioId { get; set; }

    public Usuario Usuario { get; set; } = null!;

    public DateTimeOffset Fecha { get; set; }

    public string? Comentario { get; set; }
}
