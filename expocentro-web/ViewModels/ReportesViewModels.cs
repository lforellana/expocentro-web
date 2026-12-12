using Expocentro.Web.Services.Reportes;

namespace Expocentro.Web.ViewModels;

/// <summary>Pestañas disponibles según el rol (ver docs/permisos.md).</summary>
public record PestanasReportes(bool Eventos, bool Tickets, string Actual);

public class ReporteEventosViewModel
{
    public PeriodoReporte Periodo { get; set; } = null!;
    public PestanasReportes Pestanas { get; set; } = null!;
    public ResumenEventos Resumen { get; set; } = null!;
    public int Total { get; set; }
}

public class ReporteTicketsViewModel
{
    public PeriodoReporte Periodo { get; set; } = null!;
    public PestanasReportes Pestanas { get; set; } = null!;
    public ResumenTickets Resumen { get; set; } = null!;
    public List<(int Id, string Nombre)> Areas { get; set; } = new();
    public int? AreaId { get; set; }
    public int Total { get; set; }
}
