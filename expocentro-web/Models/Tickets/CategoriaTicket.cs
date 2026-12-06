namespace Expocentro.Web.Models;

/// <summary>Tipo de ticket dentro de un área (TI → Impresoras, Accesos…).</summary>
public class CategoriaTicket
{
    public int Id { get; set; }

    public int AreaServicioId { get; set; }

    public AreaServicio AreaServicio { get; set; } = null!;

    public string Nombre { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public bool Activo { get; set; } = true;
}
