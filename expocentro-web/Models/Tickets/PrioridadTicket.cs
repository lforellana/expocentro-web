namespace Expocentro.Web.Models;

/// <summary>Prioridad de un ticket y su tiempo de respuesta esperado.</summary>
public class PrioridadTicket
{
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;

    /// <summary>Horas para atender el ticket; con esto se calcula su fecha límite.</summary>
    public int HorasRespuesta { get; set; }

    public int Orden { get; set; }

    public bool Activo { get; set; } = true;
}
