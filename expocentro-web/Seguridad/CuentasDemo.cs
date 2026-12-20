using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace Expocentro.Web.Seguridad;

/// <summary>
/// Configuración de las cuentas de demostración (sección "Demo").
/// Las contraseñas van solo en la configuración del App Service
/// (Demo__ClaveSolicitante, Demo__ClaveCoordinador, Demo__ClaveAdministrador), nunca en el repositorio.
/// </summary>
public class CuentasDemoOptions
{
    public bool Habilitado { get; set; }
    public string? ClaveSolicitante { get; set; }
    public string? ClaveCoordinador { get; set; }
    public string? ClaveAdministrador { get; set; }
}

public sealed record CuentaDemo(string Correo, string Nombre, string Rol, int DepartamentoId);

/// <summary>
/// Tres cuentas ficticias (una por rol) para que alguien externo, como el docente del curso,
/// pruebe la app sin una cuenta de Microsoft de la CCIC. Vienen apagadas: se encienden con
/// Demo:Habilitado=true y una contraseña de al menos 12 caracteres por cuenta.
/// </summary>
public class CuentasDemo
{
    /// <summary>Dominio ficticio (.demo no es un dominio real): identifica a las cuentas demo.</summary>
    public const string Dominio = "@expocentro.demo";

    public const int LargoMinimoClave = 12;

    /// <summary>Límite de intentos de inicio de sesión demo por IP (Program.cs).</summary>
    public const string PoliticaIntentos = "login-demo";

    public static readonly IReadOnlyList<CuentaDemo> Todas = new[]
    {
        new CuentaDemo("demo.solicitante" + Dominio, "Solicitante Demostración", Roles.Solicitante, 4),
        new CuentaDemo("demo.coordinador" + Dominio, "Coordinador Demostración", Roles.Coordinador, 2),
        new CuentaDemo("demo.admin" + Dominio, "Administrador Demostración", Roles.Administrador, 1)
    };

    private readonly CuentasDemoOptions _opciones;

    public CuentasDemo(IOptions<CuentasDemoOptions> opciones)
    {
        _opciones = opciones.Value;
    }

    public static bool EsDemo(string? correo) =>
        correo != null && correo.Trim().EndsWith(Dominio, StringComparison.OrdinalIgnoreCase);

    /// <summary>Hay al menos una cuenta demo activa.</summary>
    public bool Habilitado => _opciones.Habilitado && Todas.Any(c => ClaveValida(Clave(c)));

    /// <summary>Devuelve la cuenta si el correo y la contraseña coinciden; si no, null.</summary>
    public CuentaDemo? Validar(string? correo, string? clave)
    {
        if (!_opciones.Habilitado || string.IsNullOrEmpty(correo) || string.IsNullOrEmpty(clave))
        {
            return null;
        }

        var cuenta = Todas.FirstOrDefault(c =>
            string.Equals(c.Correo, correo.Trim(), StringComparison.OrdinalIgnoreCase));

        var esperada = cuenta == null ? null : Clave(cuenta);

        // Se compara siempre (aunque la cuenta no exista) y en tiempo constante
        var coincide = CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(clave)),
            SHA256.HashData(Encoding.UTF8.GetBytes(esperada ?? Guid.NewGuid().ToString())));

        return coincide && cuenta != null && ClaveValida(esperada) ? cuenta : null;
    }

    private string? Clave(CuentaDemo cuenta) => cuenta.Rol switch
    {
        Roles.Solicitante => _opciones.ClaveSolicitante,
        Roles.Coordinador => _opciones.ClaveCoordinador,
        Roles.Administrador => _opciones.ClaveAdministrador,
        _ => null
    };

    private static bool ClaveValida(string? clave) =>
        !string.IsNullOrWhiteSpace(clave) && clave.Length >= LargoMinimoClave;
}
