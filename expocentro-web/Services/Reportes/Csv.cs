using System.Globalization;
using System.Text;

namespace Expocentro.Web.Services.Reportes;

/// <summary>
/// Genera archivos CSV que Excel abre directo con tildes y ñ:
/// UTF-8 con BOM, separador coma, saltos de línea CRLF y comillas donde haga falta.
/// </summary>
public static class Csv
{
    public const string TipoContenido = "text/csv; charset=utf-8";

    public static byte[] Generar(IEnumerable<IEnumerable<object?>> filas)
    {
        var sb = new StringBuilder();
        foreach (var fila in filas)
        {
            sb.Append(string.Join(",", fila.Select(Celda)));
            sb.Append("\r\n");
        }

        var preambulo = Encoding.UTF8.GetPreamble();
        var contenido = Encoding.UTF8.GetBytes(sb.ToString());
        return [.. preambulo, .. contenido];
    }

    public static string Celda(object? valor)
    {
        var texto = valor switch
        {
            null => "",
            DateTimeOffset d => Fechas.ALocal(d).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            DateTime d => d.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            double d => d.ToString("0.#", CultureInfo.InvariantCulture),
            bool b => b ? "Sí" : "No",
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => valor.ToString() ?? ""
        };

        // Evitar que Excel interprete el texto como fórmula (inyección CSV):
        // si empieza con = + - @ o tabulador, se antepone un apóstrofo.
        // Los números negativos no son texto del usuario y se dejan igual.
        if (texto.Length > 0 && "=+-@\t\r".Contains(texto[0]) && valor is string)
        {
            texto = "'" + texto;
        }

        return texto.IndexOfAny([',', '"', '\r', '\n']) >= 0
            ? "\"" + texto.Replace("\"", "\"\"") + "\""
            : texto;
    }
}
