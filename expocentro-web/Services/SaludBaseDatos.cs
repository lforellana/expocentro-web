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
