namespace Expocentro.Web.Models;

/// <summary>
/// Archivo adjunto a un ticket. Mismas reglas que los adjuntos de
/// solicitudes (ValidadorArchivos): PDF, JPG o PNG de hasta 5 MB.
/// </summary>
public class AdjuntoTicket
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    public Ticket Ticket { get; set; } = null!;

    public string NombreArchivo { get; set; } = string.Empty;

    public string TipoContenido { get; set; } = string.Empty;

    public long TamanoBytes { get; set; }

    public byte[] Contenido { get; set; } = Array.Empty<byte>();

    public string HashSha256 { get; set; } = string.Empty;

    public int SubidoPorUsuarioId { get; set; }

    public Usuario SubidoPorUsuario { get; set; } = null!;

    public DateTimeOffset FechaSubida { get; set; }
}
