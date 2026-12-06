namespace Expocentro.Web.ViewModels;

/// <summary>Datos de un adjunto para listarlo (sin el contenido del archivo).</summary>
public record AdjuntoResumen(
    int Id,
    string NombreArchivo,
    string TipoContenido,
    long TamanoBytes,
    string SubidoPor,
    int SubidoPorUsuarioId,
    DateTimeOffset FechaSubida);

/// <summary>Sección "Archivos adjuntos" del detalle de una solicitud.</summary>
public class AdjuntosViewModel
{
    public int SolicitudId { get; set; }

    public List<AdjuntoResumen> Adjuntos { get; set; } = new();

    /// <summary>La solicitud admite adjuntos nuevos (no está cancelada ni rechazada y no llegó al máximo).</summary>
    public bool PuedeSubir { get; set; }

    public int UsuarioActualId { get; set; }

    public bool EsCoordinacion { get; set; }

    public bool SolicitudAbierta { get; set; }

    /// <summary>Quien subió el archivo o Coordinación pueden eliminarlo mientras la solicitud está abierta.</summary>
    public bool PuedeEliminar(AdjuntoResumen adjunto) =>
        SolicitudAbierta && (EsCoordinacion || adjunto.SubidoPorUsuarioId == UsuarioActualId);
}
