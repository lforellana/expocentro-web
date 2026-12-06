namespace Expocentro.Web.Models;

/// <summary>Mensaje en la conversación de un ticket.</summary>
public class ComentarioTicket
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    public Ticket Ticket { get; set; } = null!;

    public int UsuarioId { get; set; }

    public Usuario Usuario { get; set; } = null!;

    public string Texto { get; set; } = string.Empty;

    /// <summary>Nota interna: solo la ven los agentes del área, no el solicitante.</summary>
    public bool EsInterno { get; set; }

    public DateTimeOffset Fecha { get; set; }
}
