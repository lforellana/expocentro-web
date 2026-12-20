using System.Text.RegularExpressions;
using Expocentro.Web.Services.Ayuda;

namespace Expocentro.Web.Tests;

/// <summary>
/// Manual de usuario (docs/manual.md) y su versión en la app (/ayuda).
/// </summary>
public class ManualUsuarioTests
{
    private const string Ejemplo = """
        # Manual

        Introducción con [enlace a agentes](#agente-de-área).

        ## Visitantes

        > **Para:** todos

        ![Captura](../expocentro-web/wwwroot/images/manual/x.png)

        <script>alert(1)</script>

        ## Agente de área

        > **Para:** agentes, responsables de área, Administración

        Texto.
        """;

    private static string Raiz()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "docs", "manual.md")))
        {
            dir = dir.Parent;
        }
        return dir?.FullName ?? throw new DirectoryNotFoundException("No se encontró docs/manual.md");
    }

    [Fact]
    public void Separa_secciones_con_su_audiencia_y_quita_el_titulo_principal()
    {
        var manual = ManualUsuario.Desde(Ejemplo);

        Assert.DoesNotContain("<h1", manual.Introduccion);
        Assert.Contains("Introducción", manual.Introduccion);
        Assert.Equal(new[] { "Visitantes", "Agente de área" }, manual.Secciones.Select(s => s.Titulo));
        Assert.Equal(new HashSet<Audiencia> { Audiencia.Todos }, manual.Secciones[0].Para);
        Assert.Equal(new HashSet<Audiencia> { Audiencia.Agentes, Audiencia.Responsables, Audiencia.Administracion },
            manual.Secciones[1].Para);
        Assert.Equal("agente-de-área", manual.Secciones[1].Id);
    }

    [Fact]
    public void Las_imagenes_se_sirven_desde_la_raiz_del_sitio_y_el_html_se_escapa()
    {
        var html = ManualUsuario.Desde(Ejemplo).Secciones[0].Html;

        Assert.Contains("src=\"/images/manual/x.png\"", html);
        Assert.Contains("loading=\"lazy\"", html);
        Assert.DoesNotContain("<script>", html);
    }

    [Fact]
    public void Una_seccion_sin_Para_es_un_error()
    {
        Assert.Throws<FormatException>(() => ManualUsuario.Desde("## Sección\n\nTexto sin audiencia."));
    }

    [Fact]
    public void El_manual_real_tiene_audiencia_en_cada_seccion_y_cubre_todos_los_roles()
    {
        var manual = ManualUsuario.Cargar(Path.Combine(Raiz(), "docs", "manual.md"));

        Assert.True(manual.Secciones.Count >= 8);
        foreach (var audiencia in Enum.GetValues<Audiencia>())
        {
            Assert.Contains(manual.Secciones, s => s.Para.Contains(audiencia));
        }
    }

    [Fact]
    public void Las_capturas_del_manual_existen()
    {
        var raiz = Raiz();
        var texto = File.ReadAllText(Path.Combine(raiz, "docs", "manual.md"));
        var imagenes = Regex.Matches(texto, @"!\[[^\]]+\]\((?<ruta>[^)]+)\)").Select(m => m.Groups["ruta"].Value).ToList();

        Assert.NotEmpty(imagenes);
        foreach (var ruta in imagenes)
        {
            Assert.StartsWith(ManualUsuario.PrefijoWwwroot, ruta);
            Assert.True(File.Exists(Path.Combine(raiz, "docs", ruta)), $"Falta la captura {ruta}");
        }
    }

    [Fact]
    public void Los_enlaces_internos_del_manual_llevan_a_un_titulo()
    {
        var manual = ManualUsuario.Cargar(Path.Combine(Raiz(), "docs", "manual.md"));
        var html = manual.Introduccion + string.Concat(manual.Secciones.Select(s => s.Html));
        var ids = Regex.Matches(html, @"<h[1-6] id=""([^""]+)""").Select(m => m.Groups[1].Value).ToHashSet();
        var enlaces = Regex.Matches(html, @"href=""#([^""]+)""").Select(m => Uri.UnescapeDataString(m.Groups[1].Value)).ToList();

        Assert.NotEmpty(enlaces);
        Assert.All(enlaces, e => Assert.Contains(e, ids));
    }
}
