namespace Expocentro.Web.Models;

/// <summary>
/// Área que atiende tickets: TI, Marketing, Servicios Generales…
/// Agregar un área nueva es solo un registro, no código nuevo.
/// </summary>
public class AreaServicio
{
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;

    /// <summary>Prefijo del código de los tickets del área (TI-2026-0001).</summary>
    public string Prefijo { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    /// <summary>Icono de Bootstrap Icons para el menú (bi-pc-display…).</summary>
    public string Icono { get; set; } = "bi-ticket";

    /// <summary>Buzón al que se avisa de tickets nuevos; null = se avisa a los agentes.</summary>
    public string? CorreoNotificacion { get; set; }

    public bool Activo { get; set; } = true;

    public ICollection<CategoriaTicket> Categorias { get; set; } = new List<CategoriaTicket>();

    public ICollection<AgenteArea> Agentes { get; set; } = new List<AgenteArea>();
}
