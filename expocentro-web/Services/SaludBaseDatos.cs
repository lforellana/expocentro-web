using Expocentro.Web.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Expocentro.Web.Services;

/// <summary>
/// Chequeo de salud para /salud: la app responde y llega a PostgreSQL.
/// Lo usan el monitoreo de disponibilidad y la revisión después de cada despliegue.
/// </summary>
public class SaludBaseDatos : IHealthCheck
{
    private readonly ApplicationDbContext _context;

    public SaludBaseDatos(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("Sin conexión a PostgreSQL");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Error al consultar PostgreSQL", ex);
        }
    }
}

/// <summary>
/// Respuesta JSON de /api/salud para el monitoreo de disponibilidad.
/// Siempre la misma forma; nunca incluye mensajes de error ni datos de nadie.
/// </summary>
public static class SaludRespuesta
{
    public static Task EscribirAsync(HttpContext context, HealthReport reporte)
    {
        var sano = reporte.Status == HealthStatus.Healthy;
        var baseDatos = reporte.Entries.TryGetValue("base-de-datos", out var bd) && bd.Status == HealthStatus.Healthy;

        return context.Response.WriteAsJsonAsync(new
        {
            ok = sano,
            estado = sano ? "ok" : "falla",
            baseDatos = baseDatos ? "ok" : "falla",
            duracionMs = (int)reporte.TotalDuration.TotalMilliseconds,
            hora = DateTimeOffset.UtcNow
        });
    }
}
