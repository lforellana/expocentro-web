using System.Security.Claims;
using Expocentro.Web.Data;
using Expocentro.Web.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace Expocentro.Web.Services.Reportes;

/// <summary>Período del reporte en fechas locales de Honduras (ambos días incluidos).</summary>
public record PeriodoReporte(DateOnly Desde, DateOnly Hasta)
{
    private static readonly TimeSpan Offset = TimeSpan.FromHours(-6);

    // Npgsql solo acepta DateTimeOffset en UTC para columnas timestamptz
    public DateTimeOffset InicioUtc => new DateTimeOffset(Desde.ToDateTime(TimeOnly.MinValue), Offset).ToUniversalTime();
    public DateTimeOffset FinUtc => new DateTimeOffset(Hasta.AddDays(1).ToDateTime(TimeOnly.MinValue), Offset).ToUniversalTime();

    /// <summary>Normaliza el filtro: por defecto los últimos 30 días; si vienen al revés, se invierten.</summary>
    public static PeriodoReporte Crear(DateOnly? desde, DateOnly? hasta)
    {
        var hoy = DateOnly.FromDateTime(Fechas.Ahora());
        var h = hasta ?? hoy;
        var d = desde ?? h.AddDays(-29);
        return d <= h ? new PeriodoReporte(d, h) : new PeriodoReporte(h, d);
    }

    public string Texto => $"{Desde:dd/MM/yyyy} – {Hasta:dd/MM/yyyy}";
    public string ParaArchivo => $"{Desde:yyyyMMdd}-{Hasta:yyyyMMdd}";
}

/// <summary>
/// Consulta los datos de los reportes. Quién ve qué se decide aquí y en
/// ReportesController (ver docs/permisos.md).
/// </summary>
public class ReportesService
{
    private readonly ApplicationDbContext _context;

    public ReportesService(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>Solicitudes de eventos (internas y externas) creadas en el período.</summary>
    public async Task<List<FilaSolicitudReporte>> SolicitudesAsync(PeriodoReporte p)
    {
        var datos = await _context.SolicitudesEvento.AsNoTracking()
            .Where(x => x.FechaCreacion >= p.InicioUtc && x.FechaCreacion < p.FinUtc)
            .OrderBy(x => x.FechaCreacion)
            .Select(x => new
            {
                x.Id, x.Codigo, x.NombreEvento, x.TipoEvento,
                Estado = x.Estado.Nombre,
                Departamento = x.DepartamentoCargo.Nombre,
                Salon = x.Salon.Nombre,
                x.FechaHoraInicio, x.FechaHoraFin, x.CantidadPersonas, x.FechaCreacion,
                Historial = x.HistorialEstados
                    .Select(h => new { Estado = h.EstadoSolicitud.Nombre, h.FechaCambio })
                    .ToList()
            })
            .ToListAsync();

        DateTimeOffset? Primera(IEnumerable<(string Estado, DateTimeOffset Fecha)> h, params string[] estados) =>
            h.Where(e => estados.Contains(e.Estado)).Select(e => (DateTimeOffset?)e.Fecha).Min();

        return datos.Select(x =>
        {
            var h = x.Historial.Select(e => (e.Estado, e.FechaCambio)).ToList();
            var decision = h.Where(e => e.Estado is Estados.Aprobada or Estados.Rechazada)
                .OrderBy(e => e.FechaCambio).FirstOrDefault();

            return new FilaSolicitudReporte(
                x.Id, x.Codigo, x.NombreEvento, x.TipoEvento, x.Estado, x.Departamento, x.Salon,
                x.FechaHoraInicio, x.FechaHoraFin, x.CantidadPersonas, x.FechaCreacion,
                Primera(h, Estados.Enviada),
                Primera(h, Estados.EnRevision),
                decision.Estado != null ? decision.FechaCambio : null,
                decision.Estado);
        }).ToList();
    }

    /// <summary>
    /// Áreas cuyos reportes de tickets puede ver el usuario:
    /// el Administrador todas; el responsable de un área, solo la suya.
    /// </summary>
    public async Task<List<(int Id, string Nombre)>> AreasVisiblesAsync(ClaimsPrincipal usuario)
    {
        var areas = _context.AreasServicio.AsNoTracking();

        if (!usuario.EsAdministrador())
        {
            var id = usuario.ObtenerUsuarioId();
            areas = areas.Where(a => a.Agentes.Any(x => x.UsuarioId == id && x.Activo && x.EsResponsable));
        }

        return (await areas.OrderBy(a => a.Id).Select(a => new { a.Id, a.Nombre }).ToListAsync())
            .Select(a => (a.Id, a.Nombre)).ToList();
    }

    /// <summary>Tickets creados en el período, de las áreas indicadas.</summary>
    public async Task<List<FilaTicketReporte>> TicketsAsync(PeriodoReporte p, IReadOnlyCollection<int> areas)
    {
        var datos = await _context.Tickets.AsNoTracking()
            .Where(x => x.FechaCreacion >= p.InicioUtc && x.FechaCreacion < p.FinUtc
                && areas.Contains(x.CategoriaTicket.AreaServicioId))
            .OrderBy(x => x.FechaCreacion)
            .Select(x => new FilaTicketReporte(
                x.Id, x.Codigo,
                x.CategoriaTicket.AreaServicio.Nombre,
                x.CategoriaTicket.Nombre,
                x.PrioridadTicket.Nombre,
                x.EstadoTicket.Nombre,
                x.Departamento.Nombre,
                x.AsignadoUsuario != null ? x.AsignadoUsuario.Nombre : null,
                x.FechaCreacion, x.FechaLimite, x.FechaResolucion, x.FechaCierre))
            .ToListAsync();

        return datos;
    }
}
