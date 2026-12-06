using System.Security.Cryptography;

namespace Expocentro.Web.Seguridad;

/// <summary>
/// Agrega cabeceras de seguridad a todas las respuestas (CSP, nosniff,
/// anti-clickjacking, referrer y permisos del navegador).
/// </summary>
public static class CabecerasSeguridad
{
    private const string ClaveNonce = "csp-nonce";

    // Orígenes externos permitidos (iconos y calendario desde jsDelivr)
    private const string Cdn = "https://cdn.jsdelivr.net";

    /// <summary>
    /// Nonce de la petición actual, para los &lt;script&gt; en línea:
    /// <c>&lt;script nonce="@Context.NonceCsp()"&gt;</c>.
    /// </summary>
    public static string NonceCsp(this HttpContext context) =>
        context.Items[ClaveNonce] as string ?? string.Empty;

    public static IApplicationBuilder UseCabecerasSeguridad(
        this IApplicationBuilder app,
        IWebHostEnvironment entorno)
    {
        // En desarrollo, la recarga en caliente usa WebSockets a localhost
        var connectSrc = entorno.IsDevelopment()
            ? "'self' ws://localhost:* wss://localhost:*"
            : "'self'";

        return app.Use(async (context, next) =>
        {
            var nonce = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
            context.Items[ClaveNonce] = nonce;

            var csp = string.Join("; ",
                "default-src 'self'",
                $"script-src 'self' 'nonce-{nonce}' {Cdn}",
                // 'unsafe-inline' en estilos: atributos style="" en vistas y estilos de FullCalendar/Bootstrap
                $"style-src 'self' 'unsafe-inline' {Cdn}",
                $"font-src 'self' {Cdn}",
                "img-src 'self' data:",
                $"connect-src {connectSrc}",
                // Cerrar sesión redirige a Microsoft después de un POST
                "form-action 'self' https://login.microsoftonline.com",
                "frame-ancestors 'none'",
                "base-uri 'self'",
                "object-src 'none'");

            var h = context.Response.Headers;
            h["Content-Security-Policy"] = csp;
            h["X-Content-Type-Options"] = "nosniff";
            h["X-Frame-Options"] = "DENY";
            h["Referrer-Policy"] = "strict-origin-when-cross-origin";
            h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";

            await next();
        });
    }
}
