namespace Expocentro.Web.Models;

/// <summary>
/// Usuario que atiende los tickets de un área. Ser agente no es un rol
/// global: un usuario puede ser Solicitante y agente de TI a la vez.
/// </summary>
public class AgenteArea
{
    public int Id { get; set; }

    public int AreaServicioId { get; set; }

    public AreaServicio AreaServicio { get; set; } = null!;

    public int UsuarioId { get; set; }

    public Usuario Usuario { get; set; } = null!;

    /// <summary>Responsable del área: asigna tickets y ve los indicadores.</summary>
    public bool EsResponsable { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaAsignacion { get; set; }
}
