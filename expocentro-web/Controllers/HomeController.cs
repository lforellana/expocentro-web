using System.Diagnostics;
using Expocentro.Web.Data;
using Expocentro.Web.Models;
using Expocentro.Web.Seguridad;
using Expocentro.Web.Services;
using Expocentro.Web.Services.Ayuda;
using Expocentro.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Expocentro.Web.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<HomeController> _logger;

    public HomeController(ApplicationDbContext context, ILogger<HomeController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // INICIO
    // Sin sesión: página pública de bienvenida (buscadores, enlaces compartidos,
    // PWA instalada). Con sesión: panel principal del empleado.
    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return View("Bienvenida");
        }

        var usuarioId = User.ObtenerUsuarioId();

        var mias = _context.SolicitudesEvento
            .Where(x => x.SolicitanteUsuarioId == usuarioId
                && x.TipoEvento == TipoEvento.Interno);

        var conteos = await mias
            .GroupBy(x => x.Estado.Nombre)
            .Select(g => new { Estado = g.Key, Total = g.Count() })
            .ToDictionaryAsync(x => x.Estado, x => x.Total);

        var model = new HomeDashboardViewModel
        {
            NombreUsuario = User.ObtenerNombre(),
            TotalSolicitudes = conteos.Values.Sum(),
            TotalBorradores = conteos.GetValueOrDefault(Estados.Borrador),
            TotalPendientes =
                conteos.GetValueOrDefault(Estados.Enviada)
                + conteos.GetValueOrDefault(Estados.EnRevision),
            TotalAprobadas = conteos.GetValueOrDefault(Estados.Aprobada),
            SolicitudesRecientes = await mias
                .Include(x => x.Salon)
                .Include(x => x.Estado)
                .OrderByDescending(x => x.FechaActualizacion)
                .Take(5)
                .ToListAsync(),
            EsCoordinador = User.EsCoordinador()
        };

        if (model.EsCoordinador)
        {
            model.PorRevisar = await _context.SolicitudesEvento
                .CountAsync(x => x.Estado.Nombre == Estados.Enviada);

            model.EnRevision = await _context.SolicitudesEvento
                .CountAsync(x => x.Estado.Nombre == Estados.EnRevision);

            var ahora = Fechas.Ahora();
            var limite = ahora.Date.AddDays(8);

            model.ProximosEventos = await _context.SolicitudesEvento
                .Include(x => x.Salon)
                .Include(x => x.Estado)
                .Where(x => x.Estado.Nombre == Estados.Aprobada
                    && x.FechaHoraFin >= ahora
                    && x.FechaHoraInicio < limite)
                .OrderBy(x => x.FechaHoraInicio)
                .Take(8)
                .ToListAsync();
        }

        return View(model);
    }

    // PÁGINAS PÚBLICAS

    [AllowAnonymous]
    [HttpGet("/espacios")]
    public IActionResult Espacios()
    {
        return View();
    }

    [AllowAnonymous]
    [HttpGet("/servicios")]
    public IActionResult Servicios()
    {
        return View();
    }

    [AllowAnonymous]
    [HttpGet("/como-llegar")]
    public IActionResult ComoLlegar()
    {
        return View();
    }

    [AllowAnonymous]
    [HttpGet("/privacidad")]
    public IActionResult Privacy()
    {
        return View();
    }

    // MANUAL DE USUARIO (docs/manual.md)
    // Muestra primero las secciones del rol de quien lo abre; ?todo=true muestra todas.
    [AllowAnonymous]
    [HttpGet("/ayuda")]
    public async Task<IActionResult> Ayuda([FromServices] ManualUsuario manual, bool todo = false)
    {
        var audiencias = new HashSet<Audiencia> { Audiencia.Todos };
        var perfil = new List<string>();

        if (User.Identity?.IsAuthenticated == true)
        {
            audiencias.Add(Audiencia.Empleados);
            perfil.Add("empleados");

            var usuarioId = User.ObtenerUsuarioId();
            var agente = await _context.AgentesArea
                .Where(x => x.UsuarioId == usuarioId && x.Activo)
                .Select(x => x.EsResponsable)
                .ToListAsync();
            if (agente.Count > 0) { audiencias.Add(Audiencia.Agentes); perfil.Add("agentes de área"); }
            if (agente.Any(x => x)) { audiencias.Add(Audiencia.Responsables); perfil.Add("responsables de área"); }
            if (User.EsCoordinador()) { audiencias.Add(Audiencia.Coordinacion); perfil.Add("Coordinación"); }
            if (User.EsAdministrador()) { audiencias.Add(Audiencia.Administracion); perfil.Add("Administración"); }
        }
        else
        {
            perfil.Add("visitantes");
        }

        var visibles = todo
            ? manual.Secciones.ToList()
            : manual.Secciones.Where(s => s.Para.Overlaps(audiencias)).ToList();
        var ocultas = manual.Secciones.Where(s => !visibles.Contains(s)).Select(s => s.Id).ToList();

        // Los enlaces del índice a secciones ocultas abren el manual completo
        // (Markdig escribe los acentos del enlace en %XX; el id del título queda tal cual)
        string Enlazar(string html) => ocultas.Aggregate(html, (h, id) => h
            .Replace($"href=\"#{id}\"", $"href=\"/ayuda?todo=true#{id}\"")
            .Replace($"href=\"#{Uri.EscapeDataString(id)}\"", $"href=\"/ayuda?todo=true#{id}\""));

        return View(new AyudaViewModel
        {
            Introduccion = Enlazar(manual.Introduccion),
            Secciones = visibles.Select(s => s with { Html = Enlazar(s.Html) }).ToList(),
            Ocultas = ocultas.Count,
            Todo = todo,
            Perfil = string.Join(", ", perfil)
        });
    }

    // PÁGINAS DE ESTADO (404 y otros errores sin contenido)
    // Program.cs re-ejecuta aquí cualquier respuesta 4xx/5xx vacía
    // (UseStatusCodePagesWithReExecute), conservando el código original.
    // Sin restricción de verbo: un POST que termina en 404 también llega aquí.

    [AllowAnonymous]
    [Route("/estado/{codigo:int}")]
    public IActionResult Estado(int codigo)
    {
        // Acceso directo a /estado/xxx (sin re-ejecución): tratarlo como 404
        if (HttpContext.Features.Get<IStatusCodeReExecuteFeature>() == null)
        {
            codigo = StatusCodes.Status404NotFound;
        }

        Response.StatusCode = codigo;
        return View(codigo);
    }

    [AllowAnonymous]
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public IActionResult Error()
    {
        var seguimiento = Activity.Current?.Id ?? HttpContext.TraceIdentifier;

        // El usuario ve el código de seguimiento; aquí queda junto al error
        // para encontrarlo en los registros (docs/operacion.md).
        var fallo = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        if (fallo != null)
        {
            _logger.LogError(fallo.Error,
                "Error no controlado en {Ruta} · seguimiento {Seguimiento} · usuario {UsuarioId}",
                fallo.Path, seguimiento,
                User.Identity?.IsAuthenticated == true ? User.ObtenerUsuarioId() : (int?)null);
        }

        return View(new ErrorViewModel { RequestId = seguimiento });
    }
}
