using System.Text.Json;
using Expocentro.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Expocentro.Web.Tests;

/// <summary>
/// Respuesta JSON de /api/salud: siempre la misma forma y sin detalles del error.
/// </summary>
public class SaludTests
{
    private static async Task<JsonElement> Responder(HealthStatus estado, Exception? error = null)
    {
        var entradas = new Dictionary<string, HealthReportEntry>
        {
            ["base-de-datos"] = new(estado, "Error al consultar PostgreSQL", TimeSpan.FromMilliseconds(12), error, null)
        };
        var reporte = new HealthReport(entradas, TimeSpan.FromMilliseconds(15));

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        await SaludRespuesta.EscribirAsync(context, reporte);

        Assert.StartsWith("application/json", context.Response.ContentType);
        context.Response.Body.Position = 0;
        var texto = await new StreamReader(context.Response.Body).ReadToEndAsync();

        Assert.DoesNotContain("PostgreSQL", texto);        // nada de mensajes internos
        Assert.DoesNotContain("contraseña", texto);
        return JsonDocument.Parse(texto).RootElement;
    }

    [Fact]
    public async Task Con_la_base_disponible_responde_ok_true()
    {
        var json = await Responder(HealthStatus.Healthy);

        Assert.True(json.GetProperty("ok").GetBoolean());
        Assert.Equal("ok", json.GetProperty("estado").GetString());
        Assert.Equal("ok", json.GetProperty("baseDatos").GetString());
        Assert.Equal(15, json.GetProperty("duracionMs").GetInt32());
    }

    [Fact]
    public async Task Si_la_base_falla_responde_ok_false_sin_detalles_del_error()
    {
        var json = await Responder(HealthStatus.Unhealthy,
            new InvalidOperationException("Host=servidor;Password=contraseña"));

        Assert.False(json.GetProperty("ok").GetBoolean());
        Assert.Equal("falla", json.GetProperty("estado").GetString());
        Assert.Equal("falla", json.GetProperty("baseDatos").GetString());
    }
}
