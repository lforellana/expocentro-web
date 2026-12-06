using System.Security.Cryptography;

namespace Expocentro.Web.Services;

/// <summary>
/// Lee un archivo subido, lo valida con <see cref="ValidadorArchivos"/> y
/// calcula su SHA-256. Lo usan los adjuntos de solicitudes y de tickets.
/// </summary>
public sealed record ArchivoSubido(ValidadorArchivos.Resultado Validacion, byte[] Contenido, string HashSha256)
{
    public static async Task<ArchivoSubido> LeerAsync(IFormFile archivo)
    {
        await using var memoria = new MemoryStream();

        await using (var origen = archivo.OpenReadStream())
        {
            await origen.CopyToAsync(memoria);
        }

        memoria.Position = 0;

        var validacion = ValidadorArchivos.Validar(archivo.FileName, memoria.Length, memoria);

        if (!validacion.EsValido)
            return new ArchivoSubido(validacion, Array.Empty<byte>(), string.Empty);

        var contenido = memoria.ToArray();

        return new ArchivoSubido(validacion, contenido, Convert.ToHexStringLower(SHA256.HashData(contenido)));
    }
}
