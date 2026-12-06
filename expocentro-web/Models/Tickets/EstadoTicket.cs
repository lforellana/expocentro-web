namespace Expocentro.Web.Models;

/// <summary>Estado de un ticket (Nuevo, Asignado, En proceso…).</summary>
public class EstadoTicket
{
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    /// <summary>Un ticket en estado final (Cerrado, Cancelado) ya no cambia.</summary>
    public bool EsFinal { get; set; }

    public int Orden { get; set; }

    public bool Activo { get; set; } = true;
}
