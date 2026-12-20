using System.Security.Claims;
using Expocentro.Web.Data;
using Expocentro.Web.Models;
using Expocentro.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace Expocentro.Web.Seguridad;

/// <summary>
/// Vincula la identidad de Entra ID con la tabla Usuarios:
/// crea el usuario la primera vez que inicia sesión, actualiza
/// su nombre/correo y construye los claims de la aplicación.
/// </summary>
public class UsuarioSincronizacionService
{
    public const int DepartamentoSinAsignarId = 5;

    private const string ClaimObjectId =
        "http://schemas.microsoft.com/identity/claims/objectidentifier";

    private readonly ApplicationDbContext _context;
    private readonly ILogger<UsuarioSincronizacionService> _logger;
    private readonly AuditoriaService _auditoria;

    public UsuarioSincronizacionService(
        ApplicationDbContext context,
        ILogger<UsuarioSincronizacionService> logger,
        AuditoriaService auditoria)
    {
        _context = context;
        _logger = logger;
        _auditoria = auditoria;
    }

    /// <summary>
    /// Sincroniza el usuario de Entra ID. Devuelve null si el
    /// usuario está desactivado en la aplicación.
    /// </summary>
    public async Task<ClaimsIdentity?> SincronizarEntraAsync(
        ClaimsPrincipal principal)
    {
        var objectId =
            principal.FindFirst(ClaimObjectId)?.Value
            ?? principal.FindFirst("oid")?.Value;

        var correo = (
            principal.FindFirst("preferred_username")?.Value
            ?? principal.FindFirst(ClaimTypes.Email)?.Value
            ?? principal.FindFirst("email")?.Value
            ?? principal.FindFirst(ClaimTypes.Upn)?.Value
            ?? string.Empty).Trim().ToLowerInvariant();

        var nombre =
            principal.FindFirst("name")?.Value
            ?? correo;

        if (string.IsNullOrEmpty(objectId) && string.IsNullOrEmpty(correo))
        {
            throw new InvalidOperationException(
                "El token de Entra ID no contiene 'oid' ni correo.");
        }

        var usuario = await _context.Usuarios
            .Include(x => x.Departamento)
            .FirstOrDefaultAsync(x =>
                (objectId != null && x.EntraObjectId == objectId)
                || (correo != "" && x.Correo.ToLower() == correo));

        if (usuario == null)
        {
            usuario = new Usuario
            {
                EntraObjectId = objectId,
                Nombre = nombre,
                Correo = correo,
                DepartamentoId = DepartamentoSinAsignarId,
                Rol = Roles.Solicitante,
                Activo = true
            };

            _context.Usuarios.Add(usuario);

            _logger.LogInformation(
                "Nuevo usuario registrado desde Entra ID: {Correo}", correo);

            _auditoria.RegistrarComo(usuario,
                AccionesAuditoria.UsuarioRegistro,
                "Usuario registrado automáticamente en su primer inicio de sesión con Entra ID.");
        }
        else
        {
            usuario.EntraObjectId ??= objectId;
            usuario.Nombre = nombre;

            if (correo != "")
            {
                usuario.Correo = correo;
            }
        }

        var rolesEntra = principal.Claims
            .Where(c => c.Type == "roles" || c.Type == ClaimTypes.Role)
            .Select(c => c.Value)
            .Where(r => Roles.Todos.Contains(r))
            .ToList();

        // Si Entra ID asigna un rol mayor que el de la BD, se guarda en la BD
        // (lo usan, por ejemplo, las notificaciones a Coordinación).
        // Nunca se baja el rol: el asignado manualmente en "Usuarios" se respeta.
        var rolEntraMayor = rolesEntra.MaxBy(Roles.Nivel);

        if (rolEntraMayor != null && Roles.Nivel(rolEntraMayor) > Roles.Nivel(usuario.Rol))
        {
            _logger.LogInformation(
                "Rol de {Correo} actualizado desde Entra ID: {Anterior} -> {Nuevo}",
                usuario.Correo, usuario.Rol, rolEntraMayor);

            _auditoria.RegistrarComo(usuario,
                AccionesAuditoria.UsuarioRolEntra,
                $"Rol actualizado desde el App role de Entra ID.",
                $"Rol: {usuario.Rol} → {rolEntraMayor}");

            usuario.Rol = rolEntraMayor;
        }

        if (usuario.Activo)
        {
            _auditoria.RegistrarComo(usuario,
                AccionesAuditoria.SesionInicio,
                "Inicio de sesión con Microsoft Entra ID.");
        }
        else
        {
            _auditoria.RegistrarComo(usuario,
                AccionesAuditoria.SesionRechazada,
                "Intento de inicio de sesión de un usuario desactivado.");
        }

        await _context.SaveChangesAsync();

        if (!usuario.Activo)
        {
            return null;
        }

        // Roles efectivos = rol guardado en la BD + App roles de Entra ID

        var roles = rolesEntra
            .Append(usuario.Rol)
            .Where(r => Roles.Todos.Contains(r))
            .Distinct();

        return ConstruirIdentidad(usuario, roles, "Expocentro");
    }

    /// <summary>
    /// Construye la identidad para el acceso de desarrollo (sin Entra ID).
    /// </summary>
    public async Task<ClaimsIdentity?> IdentidadDesarrolloAsync(
        int usuarioId,
        string authenticationType)
    {
        var usuario = await _context.Usuarios
            .FirstOrDefaultAsync(x => x.Id == usuarioId && x.Activo);

        if (usuario == null)
        {
            return null;
        }

        _auditoria.RegistrarComo(usuario,
            AccionesAuditoria.SesionInicio,
            "Inicio de sesión con el acceso de desarrollo.");

        await _context.SaveChangesAsync();

        var identidad = ConstruirIdentidad(
            usuario, new[] { usuario.Rol }, authenticationType);

        identidad.AddClaim(new Claim("name", usuario.Nombre));
        identidad.AddClaim(new Claim(ClaimTypes.Name, usuario.Nombre));
        identidad.AddClaim(new Claim(ClaimTypes.Email, usuario.Correo));

        return identidad;
    }

    /// <summary>
    /// Identidad de una cuenta de demostración (sin Entra ID). La crea la primera vez y le
    /// devuelve siempre el rol de la cuenta. Devuelve null si un administrador la desactivó.
    /// </summary>
    public async Task<ClaimsIdentity?> IdentidadDemoAsync(
        CuentaDemo cuenta,
        string authenticationType)
    {
        var usuario = await _context.Usuarios
            .FirstOrDefaultAsync(x => x.Correo.ToLower() == cuenta.Correo);

        if (usuario == null)
        {
            usuario = new Usuario
            {
                Nombre = cuenta.Nombre,
                Correo = cuenta.Correo,
                DepartamentoId = cuenta.DepartamentoId,
                Rol = cuenta.Rol,
                Activo = true
            };
            _context.Usuarios.Add(usuario);

            _auditoria.RegistrarComo(usuario,
                AccionesAuditoria.UsuarioRegistro,
                "Cuenta de demostración registrada en su primer inicio de sesión.");
        }

        usuario.Nombre = cuenta.Nombre;
        usuario.Rol = cuenta.Rol;

        _auditoria.RegistrarComo(usuario,
            usuario.Activo ? AccionesAuditoria.SesionInicio : AccionesAuditoria.SesionRechazada,
            usuario.Activo
                ? "Inicio de sesión con una cuenta de demostración."
                : "Intento de inicio de sesión de una cuenta de demostración desactivada.");

        await _context.SaveChangesAsync();

        if (!usuario.Activo)
        {
            return null;
        }

        var identidad = ConstruirIdentidad(usuario, new[] { usuario.Rol }, authenticationType);

        identidad.AddClaim(new Claim("name", usuario.Nombre));
        identidad.AddClaim(new Claim(ClaimTypes.Name, usuario.Nombre));
        identidad.AddClaim(new Claim(ClaimTypes.Email, usuario.Correo));
        identidad.AddClaim(new Claim(ExpocentroClaims.Demo, "true"));

        return identidad;
    }

    private static ClaimsIdentity ConstruirIdentidad(
        Usuario usuario,
        IEnumerable<string> roles,
        string authenticationType)
    {
        var identidad = new ClaimsIdentity(
            authenticationType,
            ClaimTypes.Name,
            ClaimTypes.Role);

        identidad.AddClaim(new Claim(
            ExpocentroClaims.UsuarioId,
            usuario.Id.ToString()));

        identidad.AddClaim(new Claim(
            ExpocentroClaims.Departamento,
            usuario.DepartamentoId.ToString()));

        foreach (var rol in roles)
        {
            identidad.AddClaim(new Claim(ClaimTypes.Role, rol));
        }

        return identidad;
    }
}
