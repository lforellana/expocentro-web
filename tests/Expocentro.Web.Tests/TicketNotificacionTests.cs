using Expocentro.Web.Services.Notificaciones;

namespace Expocentro.Web.Tests;

/// <summary>
/// Destinatarios de los avisos de tickets y plantilla del correo.
/// </summary>
public class TicketNotificacionTests
{
    [Fact]
    public void No_se_avisa_a_quien_hizo_la_accion()
    {
        var para = TicketNotificacionService.Destinatarios(
            new[] { "agente@ccichonduras.org", "jefe@ccichonduras.org" },
            correoActor: "Agente@CCICHONDURAS.org");

        Assert.Equal(new[] { "jefe@ccichonduras.org" }, para);
    }

    [Fact]
    public void Se_quitan_correos_vacios_y_repetidos()
    {
        var para = TicketNotificacionService.Destinatarios(
            new[] { "a@ccichonduras.org", null, " ", " A@ccichonduras.org ", "b@ccichonduras.org" },
            correoActor: null);

        Assert.Equal(new[] { "a@ccichonduras.org", "b@ccichonduras.org" }, para);
    }

    [Fact]
    public void Si_el_unico_destinatario_es_quien_actua_no_queda_nadie()
    {
        var para = TicketNotificacionService.Destinatarios(
            new[] { "agente@ccichonduras.org" }, "agente@ccichonduras.org");

        Assert.Empty(para);
    }

    [Fact]
    public void La_plantilla_omite_filas_vacias_y_escapa_el_html()
    {
        var html = PlantillaCorreo.Generar(
            "Tickets", "Nuevo ticket", "Texto",
            new (string, string?)[] { ("Ticket", "TI-2026-0001"), ("Evento", null) },
            "<script>alert(1)</script>", "Descripción", "https://app/Tickets/Details/1", "Ver ticket");

        Assert.Contains("TI-2026-0001", html);
        Assert.DoesNotContain(">Evento<", html);
        Assert.DoesNotContain("<script>", html);
        Assert.Contains("&lt;script&gt;", html);
        Assert.Contains("https://app/Tickets/Details/1", html);
    }
}
