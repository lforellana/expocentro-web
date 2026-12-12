using Expocentro.Web.Seguridad;
using Expocentro.Web.Services;
using Expocentro.Web.Services.Reportes;
using Expocentro.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Expocentro.Web.Controllers;

/// <summary>
/// Reportes del negocio: métrica clave, embudo y exportación a CSV.
/// - Eventos: Coordinación y Administrador.
/// - Tickets: Administrador (todas las áreas) y responsable de cada área (solo la suya).
/// Toda exportación queda en la auditoría.
/// </summary>
public class ReportesController : Controller
{
    private readonly ReportesService _reportes;
    private readonly AuditoriaService _auditoria;
    private readonly Data.ApplicationDbContext _context;

    public ReportesController(ReportesService reportes, AuditoriaService auditoria, Data.ApplicationDbContext context)
    {
        _reportes = reportes;
        _auditoria = auditoria;
        _context = context;
    }

    // Lleva a la primera pestaña que el usuario puede ver
    public async Task<IActionResult> Index(DateOnly? desde, DateOnly? hasta)
    {
        if (User.EsCoordinador()) return RedirectToAction(nameof(Eventos), new { desde, hasta });
        if ((await _reportes.AreasVisiblesAsync(User)).Count > 0) return RedirectToAction(nameof(Tickets), new { desde, hasta });
        return Forbid();
    }

    // ============================
    // EVENTOS
    // ============================

    [Authorize(Policy = Politicas.Coordinacion)]
    public async Task<IActionResult> Eventos(DateOnly? desde, DateOnly? hasta)
    {
        var periodo = PeriodoReporte.Crear(desde, hasta);
        var filas = await _reportes.SolicitudesAsync(periodo);

        return View(new ReporteEventosViewModel
        {
            Periodo = periodo,
            Pestanas = await PestanasAsync("eventos"),
            Resumen = ReporteCalculos.Eventos(filas),
            Total = filas.Count
        });
    }

    [Authorize(Policy = Politicas.Coordinacion)]
    public async Task<IActionResult> ExportarEventos(DateOnly? desde, DateOnly? hasta, string tipo = "detalle")
    {
        var periodo = PeriodoReporte.Crear(desde, hasta);
        var filas = await _reportes.SolicitudesAsync(periodo);
        var resumen = tipo == "resumen";

        IEnumerable<IEnumerable<object?>> datos = resumen
            ? ResumenEventosCsv(periodo, ReporteCalculos.Eventos(filas))
            : DetalleEventosCsv(filas);

        return await ArchivoAsync(datos, $"eventos-{(resumen ? "resumen" : "detalle")}-{periodo.ParaArchivo}.csv",
            $"Reporte de eventos ({(resumen ? "resumen" : "detalle")}) · {periodo.Texto}", resumen ? null : filas.Count);
    }

    // Detalle: datos del evento, sin correos ni teléfonos de personas
    private static IEnumerable<IEnumerable<object?>> DetalleEventosCsv(List<FilaSolicitudReporte> filas)
    {
        yield return ["Código", "Evento", "Tipo", "Estado actual", "Departamento", "Salón", "Inicio", "Fin", "Personas",
            "Creada", "Enviada", "Decisión", "Resultado", "Horas de respuesta"];

        foreach (var f in filas)
        {
            yield return [f.Codigo, f.Evento, f.Tipo.ToString(), f.Estado, f.Departamento, f.Salon, f.Inicio, f.Fin, f.Personas,
                f.Creada, f.Enviada, f.Decision, f.EstadoDecision, f.HorasRespuesta];
        }
    }

    private static IEnumerable<IEnumerable<object?>> ResumenEventosCsv(PeriodoReporte p, ResumenEventos r)
    {
        yield return ["Reporte de solicitudes de eventos", p.Texto];
        yield return [];
        yield return ["Indicador", "Valor"];
        yield return ["Tasa de aprobación (%)", r.TasaAprobacion];
        yield return ["Aprobadas", r.Aprobadas];
        yield return ["Rechazadas", r.Rechazadas];
        yield return ["Canceladas", r.Canceladas];
        yield return ["En borrador", r.Borradores];
        yield return ["Horas promedio de respuesta", r.HorasRespuestaPromedio];
        yield return ["Personas en eventos confirmados", r.PersonasAprobadas];
        yield return ["Eventos externos registrados", r.ExternosRegistrados];
        yield return [];
        yield return ["Embudo", "Cantidad", "% del inicio", "% de la etapa anterior"];
        foreach (var e in r.Embudo) yield return [e.Nombre, e.Cantidad, e.PorcentajeInicio, e.PorcentajeAnterior];
        yield return [];
        yield return ["Salón", "Eventos confirmados", "Personas"];
        foreach (var s in r.PorSalon) yield return [s.Salon, s.Eventos, s.Personas];
    }

    // ============================
    // TICKETS
    // ============================

    public async Task<IActionResult> Tickets(DateOnly? desde, DateOnly? hasta, int? area)
    {
        var areas = await _reportes.AreasVisiblesAsync(User);
        if (areas.Count == 0) return Forbid();

        var periodo = PeriodoReporte.Crear(desde, hasta);
        var filtro = Filtrar(areas, area);
        var filas = await _reportes.TicketsAsync(periodo, filtro);

        return View(new ReporteTicketsViewModel
        {
            Periodo = periodo,
            Pestanas = await PestanasAsync("tickets", areas.Count > 0),
            Resumen = ReporteCalculos.Tickets(filas, DateTimeOffset.UtcNow),
            Areas = areas,
            AreaId = filtro.Count == 1 && areas.Count > 1 ? filtro.First() : null,
            Total = filas.Count
        });
    }

    public async Task<IActionResult> ExportarTickets(DateOnly? desde, DateOnly? hasta, int? area, string tipo = "detalle")
    {
        var areas = await _reportes.AreasVisiblesAsync(User);
        if (areas.Count == 0) return Forbid();

        var periodo = PeriodoReporte.Crear(desde, hasta);
        var filas = await _reportes.TicketsAsync(periodo, Filtrar(areas, area));
        var resumen = tipo == "resumen";

        IEnumerable<IEnumerable<object?>> datos = resumen
            ? ResumenTicketsCsv(periodo, ReporteCalculos.Tickets(filas, DateTimeOffset.UtcNow))
            : DetalleTicketsCsv(filas);

        return await ArchivoAsync(datos, $"tickets-{(resumen ? "resumen" : "detalle")}-{periodo.ParaArchivo}.csv",
            $"Reporte de tickets ({(resumen ? "resumen" : "detalle")}) · {periodo.Texto}", resumen ? null : filas.Count);
    }

    // Detalle sin título ni descripción (pueden traer datos personales) ni nombre del solicitante
    private static IEnumerable<IEnumerable<object?>> DetalleTicketsCsv(List<FilaTicketReporte> filas)
    {
        yield return ["Código", "Área", "Categoría", "Prioridad", "Estado actual", "Departamento", "Atiende",
            "Creado", "Fecha límite", "Resuelto", "Cerrado", "Horas hasta resolver", "Resuelto a tiempo"];

        foreach (var f in filas)
        {
            yield return [f.Codigo, f.Area, f.Categoria, f.Prioridad, f.Estado, f.Departamento, f.Asignado,
                f.Creado, f.Limite, f.Resolucion, f.Cierre, f.HorasResolucion, f.Resolucion != null ? f.ATiempo : null];
        }
    }

    private static IEnumerable<IEnumerable<object?>> ResumenTicketsCsv(PeriodoReporte p, ResumenTickets r)
    {
        yield return ["Reporte de tickets", p.Texto];
        yield return [];
        yield return ["Indicador", "Valor"];
        yield return ["Resueltos a tiempo (%)", r.PorcentajeATiempo];
        yield return ["Resueltos", r.Resueltos];
        yield return ["Resueltos a tiempo", r.ResueltosATiempo];
        yield return ["Cancelados", r.Cancelados];
        yield return ["Abiertos fuera de tiempo (hoy)", r.AbiertosVencidos];
        yield return ["Horas promedio hasta resolver", r.HorasResolucionPromedio];
        yield return [];
        yield return ["Embudo", "Cantidad", "% del inicio", "% de la etapa anterior"];
        foreach (var e in r.Embudo) yield return [e.Nombre, e.Cantidad, e.PorcentajeInicio, e.PorcentajeAnterior];
        yield return [];
        yield return ["Área", "Creados", "Resueltos", "% a tiempo", "Horas promedio"];
        foreach (var a in r.PorArea) yield return [a.Area, a.Creados, a.Resueltos, a.PorcentajeATiempo, a.HorasPromedio];
    }

    // ============================
    // AUXILIARES
    // ============================

    // Solo áreas permitidas; un área ajena en la URL se ignora
    private static IReadOnlyCollection<int> Filtrar(List<(int Id, string Nombre)> areas, int? area) =>
        area != null && areas.Any(a => a.Id == area) ? [area.Value] : areas.Select(a => a.Id).ToList();

    private async Task<PestanasReportes> PestanasAsync(string actual, bool? tickets = null) =>
        new(User.EsCoordinador(), tickets ?? (await _reportes.AreasVisiblesAsync(User)).Count > 0, actual);

    private async Task<FileContentResult> ArchivoAsync(IEnumerable<IEnumerable<object?>> datos, string nombre, string descripcion, int? filas)
    {
        var bytes = Csv.Generar(datos);

        _auditoria.Registrar(AccionesAuditoria.ReporteExportar, descripcion, "Reporte", null,
            filas != null ? $"{filas} filas · {nombre}" : nombre);
        await _context.SaveChangesAsync();

        return File(bytes, Csv.TipoContenido, nombre);
    }
}
