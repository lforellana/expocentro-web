using System.Text.RegularExpressions;
using Markdig;

namespace Expocentro.Web.Services.Ayuda;

/// <summary>Para quién es una sección del manual (línea «> **Para:** …» debajo de cada título).</summary>
public enum Audiencia
{
    Todos,
    Empleados,
    Agentes,
    Responsables,
    Coordinacion,
    Administracion
}

public sealed record SeccionManual(string Id, string Titulo, IReadOnlySet<Audiencia> Para, string Html);

/// <summary>
/// Manual de usuario (docs/manual.md) convertido a HTML para la página /ayuda.
/// Es el mismo archivo que se lee en GitHub: las imágenes apuntan a
/// ../expocentro-web/wwwroot/images/manual/ y aquí se sirven desde /images/manual/.
/// </summary>
public sealed partial class ManualUsuario
{
    /// <summary>Prefijo de las imágenes en el .md (relativo a docs/) que se cambia por la raíz del sitio.</summary>
    public const string PrefijoWwwroot = "../expocentro-web/wwwroot/";

    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UsePipeTables()
        .UseAutoIdentifiers(Markdig.Extensions.AutoIdentifiers.AutoIdentifierOptions.GitHub)
        .UseBootstrap()
        .DisableHtml() // el texto se escapa: el manual no puede inyectar HTML ni scripts
        .Build();

    public string Introduccion { get; }
    public IReadOnlyList<SeccionManual> Secciones { get; }

    private ManualUsuario(string introduccion, IReadOnlyList<SeccionManual> secciones)
    {
        Introduccion = introduccion;
        Secciones = secciones;
    }

    public static ManualUsuario Cargar(string ruta) => Desde(File.ReadAllText(ruta));

    public static ManualUsuario Desde(string markdown)
    {
        var html = Markdown.ToHtml(markdown.Replace("](" + PrefijoWwwroot, "](/"), Pipeline);

        // El título del documento lo pone la vista
        html = TituloPrincipal().Replace(html, "", 1);
        html = html.Replace("<img ", "<img loading=\"lazy\" ");

        // Corta en cada <h2>: lo anterior es la introducción
        var cortes = TituloSeccion().Matches(html).Select(m => m.Index).ToList();
        var introduccion = (cortes.Count > 0 ? html[..cortes[0]] : html).Trim();

        var secciones = new List<SeccionManual>();
        for (var i = 0; i < cortes.Count; i++)
        {
            var fin = i + 1 < cortes.Count ? cortes[i + 1] : html.Length;
            var trozo = html[cortes[i]..fin].Trim();
            var titulo = TituloSeccion().Match(trozo);
            var id = titulo.Groups["id"].Value;
            var texto = System.Net.WebUtility.HtmlDecode(Etiquetas().Replace(titulo.Groups["texto"].Value, ""));

            var para = LineaPara().Match(trozo);
            if (!para.Success)
            {
                throw new FormatException($"La sección «{texto}» del manual no indica para quién es (> **Para:** …).");
            }

            secciones.Add(new SeccionManual(id, texto, LeerAudiencias(para.Groups["para"].Value, texto), trozo));
        }

        return new ManualUsuario(introduccion, secciones);
    }

    private static HashSet<Audiencia> LeerAudiencias(string texto, string seccion)
    {
        var t = texto.ToLowerInvariant();
        var resultado = new HashSet<Audiencia>();
        if (t.Contains("todos")) resultado.Add(Audiencia.Todos);
        if (t.Contains("emplead")) resultado.Add(Audiencia.Empleados);
        if (t.Contains("agente")) resultado.Add(Audiencia.Agentes);
        if (t.Contains("responsable")) resultado.Add(Audiencia.Responsables);
        if (t.Contains("coordinaci")) resultado.Add(Audiencia.Coordinacion);
        if (t.Contains("administraci")) resultado.Add(Audiencia.Administracion);

        if (resultado.Count == 0)
        {
            throw new FormatException($"La sección «{seccion}» del manual tiene un «Para:» que no se reconoce: {texto}");
        }
        return resultado;
    }

    [GeneratedRegex(@"<h1[^>]*>.*?</h1>\s*", RegexOptions.Singleline)]
    private static partial Regex TituloPrincipal();

    [GeneratedRegex(@"<h2 id=""(?<id>[^""]+)""[^>]*>(?<texto>.*?)</h2>", RegexOptions.Singleline)]
    private static partial Regex TituloSeccion();

    [GeneratedRegex(@"<strong>Para:</strong>(?<para>[^<]+)")]
    private static partial Regex LineaPara();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Etiquetas();
}
