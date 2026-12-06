namespace Expocentro.Web.Services;

/// <summary>
/// Valida en el servidor los archivos que se suben como adjuntos:
/// tamaño, extensión permitida y que el contenido real coincida con la
/// extensión (firma de bytes). No se confía en el tipo que envía el navegador.
/// </summary>
public static class ValidadorArchivos
{
    /// <summary>Tamaño máximo de un archivo: 5 MB.</summary>
    public const long TamanoMaximoBytes = 5 * 1024 * 1024;

    /// <summary>
    /// Límite de la petición HTTP completa (archivo + formulario). Es mayor que
    /// el máximo del archivo para que un archivo de 5 a 10 MB reciba un mensaje
    /// claro en lugar de un error 413.
    /// </summary>
    public const long LimitePeticionBytes = 10 * 1024 * 1024;

    /// <summary>Cantidad máxima de adjuntos por solicitud.</summary>
    public const int MaximoPorSolicitud = 5;

    private const int LargoMaximoNombre = 150;

    // Extensión → tipo MIME y firma (primeros bytes del archivo)
    private static readonly Dictionary<string, (string Tipo, byte[] Firma)> Permitidos =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = ("application/pdf", "%PDF-"u8.ToArray()),
            [".png"] = ("image/png", new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            [".jpg"] = ("image/jpeg", new byte[] { 0xFF, 0xD8, 0xFF }),
            [".jpeg"] = ("image/jpeg", new byte[] { 0xFF, 0xD8, 0xFF })
        };

    public static string ExtensionesTexto => "PDF, JPG o PNG";

    public static string AtributoAccept => string.Join(",", Permitidos.Keys);

    public record Resultado(bool EsValido, string? Error, string? TipoContenido, string? NombreSeguro)
    {
        public static Resultado Invalido(string error) => new(false, error, null, null);
    }

    /// <summary>
    /// Valida un archivo. Lee solo los primeros bytes del contenido y deja el
    /// stream en la posición inicial si se puede.
    /// </summary>
    public static Resultado Validar(string? nombreOriginal, long tamano, Stream contenido)
    {
        if (tamano <= 0)
            return Resultado.Invalido("El archivo está vacío.");

        if (tamano > TamanoMaximoBytes)
            return Resultado.Invalido(
                $"El archivo pesa {tamano / 1024.0 / 1024.0:0.#} MB; el máximo es {TamanoMaximoBytes / 1024 / 1024} MB.");

        var nombre = Sanear(nombreOriginal);
        var extension = Path.GetExtension(nombre);

        if (!Permitidos.TryGetValue(extension, out var permitido))
            return Resultado.Invalido($"Tipo de archivo no permitido. Solo se aceptan archivos {ExtensionesTexto}.");

        var cabecera = new byte[permitido.Firma.Length];
        var leidos = LeerCabecera(contenido, cabecera);

        if (leidos < cabecera.Length || !cabecera.AsSpan().SequenceEqual(permitido.Firma))
            return Resultado.Invalido(
                $"El contenido del archivo no corresponde a un {extension.TrimStart('.').ToUpperInvariant()} válido.");

        return new Resultado(true, null, permitido.Tipo, nombre);
    }

    /// <summary>
    /// Quita rutas y caracteres problemáticos del nombre ("../../x.pdf" → "x.pdf")
    /// y lo recorta conservando la extensión.
    /// </summary>
    public static string Sanear(string? nombreOriginal)
    {
        var nombre = Path.GetFileName((nombreOriginal ?? string.Empty).Replace('\\', '/'));
        var limpio = new string(nombre
            .Select(c => char.IsLetterOrDigit(c) || c is ' ' or '.' or '-' or '_' or '(' or ')' ? c : '_')
            .ToArray()).Trim(' ', '.');

        if (string.IsNullOrEmpty(limpio))
            limpio = "archivo";

        if (limpio.Length <= LargoMaximoNombre)
            return limpio;

        var extension = Path.GetExtension(limpio);
        return limpio[..(LargoMaximoNombre - extension.Length)] + extension;
    }

    private static int LeerCabecera(Stream contenido, byte[] destino)
    {
        var total = 0;

        while (total < destino.Length)
        {
            var leidos = contenido.Read(destino, total, destino.Length - total);
            if (leidos == 0) break;
            total += leidos;
        }

        if (contenido.CanSeek)
            contenido.Position = 0;

        return total;
    }
}
