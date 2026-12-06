namespace Expocentro.Web.Models;

/// <summary>
/// Archivo adjunto a una solicitud de evento (programa, plano, cotización…).
/// El contenido se guarda en la base de datos; solo lo descargan el
/// solicitante y Coordinación.
/// </summary>
public class AdjuntoSolicitud
{
    public int Id { get; set; }

    public int SolicitudEventoId { get; set; }

    public SolicitudEvento SolicitudEvento { get; set; } = null!;

    /// <summary>Nombre original del archivo, ya saneado.</summary>
    public string NombreArchivo { get; set; } = string.Empty;

    /// <summary>Tipo MIME detectado por el servidor a partir del contenido (no el que envía el navegador).</summary>
    public string TipoContenido { get; set; } = string.Empty;

    public long TamanoBytes { get; set; }

    public byte[] Contenido { get; set; } = Array.Empty<byte>();

    /// <summary>SHA-256 del contenido, para detectar duplicados y verificar integridad.</summary>
    public string HashSha256 { get; set; } = string.Empty;

    public int SubidoPorUsuarioId { get; set; }

    public Usuario SubidoPorUsuario { get; set; } = null!;

    public DateTimeOffset FechaSubida { get; set; }
}
