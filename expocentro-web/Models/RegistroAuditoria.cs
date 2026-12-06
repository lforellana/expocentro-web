namespace Expocentro.Web.Models;

/// <summary>
/// Bitácora de auditoría: quién hizo qué y cuándo. Solo se insertan
/// registros; la base de datos impide modificarlos o borrarlos.
/// </summary>
public class RegistroAuditoria
{
    public long Id { get; set; }

    /// <summary>Momento de la acción (UTC).</summary>
    public DateTimeOffset Fecha { get; set; }

    /// <summary>Usuario que hizo la acción (null si no hay usuario, p. ej. el sistema).</summary>
    public int? UsuarioId { get; set; }

    public Usuario? Usuario { get; set; }

    /// <summary>Nombre y correo al momento de la acción (por si cambian después).</summary>
    public string UsuarioNombre { get; set; } = string.Empty;

    public string? UsuarioCorreo { get; set; }

    /// <summary>Código de la acción, p. ej. "Solicitud.Enviar" (ver AccionesAuditoria).</summary>
    public string Accion { get; set; } = string.Empty;

    /// <summary>Tipo de registro afectado: Solicitud, Usuario, Salon.</summary>
    public string? Entidad { get; set; }

    public int? EntidadId { get; set; }

    /// <summary>Resumen legible de la acción.</summary>
    public string Descripcion { get; set; } = string.Empty;

    /// <summary>Detalle de los cambios ("Campo: antes → después"), si aplica.</summary>
    public string? Detalle { get; set; }

    public string? DireccionIp { get; set; }
}
