using Expocentro.Web.Models;

namespace Expocentro.Web.ViewModels;

/// <summary>Filtros y resultados de la pantalla de auditoría.</summary>
public class AuditoriaViewModel
{
    public const int TamanoPagina = 50;

    // Filtros (vienen en la URL)
    public string? Categoria { get; set; }
    public string? Texto { get; set; }
    public DateOnly? Desde { get; set; }
    public DateOnly? Hasta { get; set; }
    public string? Entidad { get; set; }
    public int? EntidadId { get; set; }
    public int Pagina { get; set; } = 1;

    // Resultados
    public List<RegistroAuditoria> Registros { get; set; } = new();
    public int Total { get; set; }

    public int TotalPaginas => Math.Max(1, (int)Math.Ceiling(Total / (double)TamanoPagina));
    public int PrimerRegistro => Total == 0 ? 0 : (Pagina - 1) * TamanoPagina + 1;
    public int UltimoRegistro => Math.Min(Pagina * TamanoPagina, Total);

    public bool HayFiltros =>
        !string.IsNullOrEmpty(Categoria) || !string.IsNullOrWhiteSpace(Texto)
        || Desde.HasValue || Hasta.HasValue || EntidadId.HasValue;
}
