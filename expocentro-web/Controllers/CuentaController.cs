using System.Security.Claims;
using Expocentro.Web.Data;
using Expocentro.Web.Seguridad;
using Expocentro.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Expocentro.Web.Controllers;

[AllowAnonymous]
public class CuentaController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ModoAutenticacion _modo;
    private readonly UsuarioSincronizacionService _usuarios;
    private readonly AuditoriaService _auditoria;

    public CuentaController(
        ApplicationDbContext context,
        ModoAutenticacion modo,
        UsuarioSincronizacionService usuarios,
        AuditoriaService auditoria)
    {
        _auditoria = auditoria;
        _context = context;
        _modo = modo;
        _usuarios = usuarios;
    }

    // PÁGINA DE INICIO DE SESIÓN (/login)
    // Explica cómo se entra y ofrece el botón de Microsoft (OAuth 2.0 / OpenID Connect).
    // La autenticación la hace Microsoft Entra ID: la app nunca ve ni guarda contraseñas.
    [HttpGet("/login")]
    public IActionResult Login(string? returnUrl = null)
    {
        var destino = Url.IsLocalUrl(returnUrl) ? returnUrl : "/";

        if (User.Identity?.IsAuthenticated == true)
        {
            return LocalRedirect(destino);
        }

        ViewData["ReturnUrl"] = destino;
        return View();
    }

    // INICIAR SESIÓN (redirige a Entra ID o al acceso de desarrollo)
    [HttpGet]
    public IActionResult Entrar(string? returnUrl = null)
    {
        var destino = Url.IsLocalUrl(returnUrl) ? returnUrl : "/";

        if (_modo.EsDesarrollo)
        {
            return RedirectToAction(
                nameof(AccesoDesarrollo),
                new { returnUrl = destino });
        }

        return Challenge(
            new AuthenticationProperties { RedirectUri = destino },
            OpenIdConnectDefaults.AuthenticationScheme);
    }

    // CERRAR SESIÓN
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Salir()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            _auditoria.Registrar(AccionesAuditoria.SesionCierre, "Cierre de sesión.");
            await _context.SaveChangesAsync();
        }

        var propiedades = new AuthenticationProperties
        {
            RedirectUri = Url.Action(nameof(SesionCerrada))
        };

        if (_modo.EsEntraId)
        {
            return SignOut(
                propiedades,
                CookieAuthenticationDefaults.AuthenticationScheme,
                OpenIdConnectDefaults.AuthenticationScheme);
        }

        return SignOut(
            propiedades,
            CookieAuthenticationDefaults.AuthenticationScheme);
    }

    [HttpGet]
    public IActionResult SesionCerrada()
    {
        return View();
    }

    // Error al volver del inicio de sesión de Microsoft
    [HttpGet]
    public IActionResult ErrorInicio(string? motivo = null)
    {
        ViewData["Desactivado"] = motivo == "desactivado";
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> AccesoDenegado(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            var destino = Url.IsLocalUrl(returnUrl) ? returnUrl : "(desconocida)";

            _auditoria.Registrar(
                AccionesAuditoria.AccesoDenegado,
                $"Intento de acceso sin permiso a {destino}.");

            await _context.SaveChangesAsync();
        }

        return View();
    }

    // ACCESO DE DESARROLLO (solo cuando Entra ID no está configurado)
    [HttpGet]
    public async Task<IActionResult> AccesoDesarrollo(string? returnUrl = null)
    {
        if (!_modo.EsDesarrollo)
        {
            return NotFound();
        }

        ViewData["ReturnUrl"] = returnUrl;

        var usuarios = await _context.Usuarios
            .Include(x => x.Departamento)
            .Where(x => x.Activo)
            .OrderBy(x => x.Id)
            .ToListAsync();

        return View(usuarios);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AccesoDesarrollo(
        int usuarioId,
        string? returnUrl = null)
    {
        if (!_modo.EsDesarrollo)
        {
            return NotFound();
        }

        var identidad = await _usuarios.IdentidadDesarrolloAsync(
            usuarioId,
            CookieAuthenticationDefaults.AuthenticationScheme);

        if (identidad == null)
        {
            return RedirectToAction(nameof(AccesoDesarrollo));
        }

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identidad));

        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
    }
}
