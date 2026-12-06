using Expocentro.Web.Data;
using Expocentro.Web.Models;
using Expocentro.Web.Seguridad;
using Expocentro.Web.Services;
using Expocentro.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Expocentro.Web.Controllers;

/// <summary>
/// Administración de las áreas que atienden tickets (TI, Marketing,
/// Servicios Generales…): datos, buzón de avisos y agentes.
/// Los agentes no se borran: se desactivan, para conservar el historial.
/// </summary>
[Authorize(Policy = Politicas.Administracion)]
public class AreasServicioController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly AuditoriaService _auditoria;

    public AreasServicioController(ApplicationDbContext context, AuditoriaService auditoria)
    {
        _context = context;
        _auditoria = auditoria;
    }

    public async Task<IActionResult> Index()
    {
        var areas = await _context.AreasServicio
            .AsNoTracking()
            .Include(x => x.Agentes.Where(a => a.Activo)).ThenInclude(x => x.Usuario)
            .OrderBy(x => x.Id)
            .ToListAsync();

        // Tickets abiertos por área, para ver la carga de cada una
        ViewData["Abiertos"] = await _context.Tickets
            .Where(x => Services.Tickets.TicketEstados.Abiertos.Contains(x.EstadoTicket.Nombre))
            .GroupBy(x => x.CategoriaTicket.AreaServicioId)
            .Select(g => new { g.Key, Total = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Total);

        return View(areas);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var area = await _context.AreasServicio.FindAsync(id);

        if (area == null)
            return NotFound();

        var model = new AreaServicioEditViewModel
        {
            Id = area.Id,
            Nombre = area.Nombre,
            Prefijo = area.Prefijo,
            Descripcion = area.Descripcion,
            CorreoNotificacion = area.CorreoNotificacion,
            Activo = area.Activo
        };

        await CargarAgentesAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AreaServicioEditViewModel model)
    {
        var area = await _context.AreasServicio.FindAsync(id);

        if (area == null)
            return NotFound();

        model.Id = id;
        model.Prefijo = area.Prefijo;

        var nombre = model.Nombre.Trim();

        if (await _context.AreasServicio.AnyAsync(x => x.Id != id && x.Nombre == nombre))
            ModelState.AddModelError(nameof(model.Nombre), "Ya existe otra área con ese nombre.");

        if (!ModelState.IsValid)
        {
            await CargarAgentesAsync(model);
            return View(model);
        }

        area.Nombre = nombre;
        area.Descripcion = string.IsNullOrWhiteSpace(model.Descripcion) ? null : model.Descripcion.Trim();
        area.CorreoNotificacion = string.IsNullOrWhiteSpace(model.CorreoNotificacion) ? null : model.CorreoNotificacion.Trim().ToLowerInvariant();
        area.Activo = model.Activo;

        var cambios = await _auditoria.CambiosAsync(area);

        if (cambios != null)
        {
            _auditoria.Registrar(
                AccionesAuditoria.AreaEditar,
                $"Área de servicio «{area.Nombre}» modificada.",
                "Area", area.Id,
                cambios);
        }

        await _context.SaveChangesAsync();

        TempData["Mensaje"] = "Área actualizada.";
        return RedirectToAction(nameof(Edit), new { id });
    }

    // ============================
    // AGENTES
    // ============================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AgregarAgente(int id, int usuarioId, bool esResponsable = false)
    {
        var area = await _context.AreasServicio.FindAsync(id);
        var usuario = await _context.Usuarios.FirstOrDefaultAsync(x => x.Id == usuarioId && x.Activo);

        if (area == null)
            return NotFound();

        if (usuario == null)
        {
            TempData["Error"] = "Seleccione un usuario activo.";
            return RedirectToAction(nameof(Edit), new { id });
        }

        // Si ya fue agente, se reactiva en lugar de duplicarlo
        var agente = await _context.AgentesArea
            .FirstOrDefaultAsync(x => x.AreaServicioId == id && x.UsuarioId == usuarioId);

        if (agente is { Activo: true })
        {
            TempData["Error"] = $"{usuario.Nombre} ya es agente del área.";
            return RedirectToAction(nameof(Edit), new { id });
        }

        if (agente == null)
        {
            agente = new AgenteArea { AreaServicioId = id, UsuarioId = usuarioId };
            _context.AgentesArea.Add(agente);
        }

        agente.Activo = true;
        agente.EsResponsable = esResponsable;
        agente.FechaAsignacion = DateTimeOffset.UtcNow;

        _auditoria.Registrar(
            AccionesAuditoria.AreaAgente,
            $"{usuario.Nombre} agregado como {(esResponsable ? "responsable" : "agente")} de «{area.Nombre}».",
            "Area", area.Id);

        await _context.SaveChangesAsync();

        TempData["Mensaje"] = $"{usuario.Nombre} ahora atiende los tickets de {area.Nombre}.";
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarResponsable(int agenteId)
    {
        var agente = await AgenteAsync(agenteId);

        if (agente == null || !agente.Activo)
            return NotFound();

        agente.EsResponsable = !agente.EsResponsable;

        _auditoria.Registrar(
            AccionesAuditoria.AreaAgente,
            agente.EsResponsable
                ? $"{agente.Usuario.Nombre} ahora es responsable de «{agente.AreaServicio.Nombre}»."
                : $"{agente.Usuario.Nombre} dejó de ser responsable de «{agente.AreaServicio.Nombre}».",
            "Area", agente.AreaServicioId);

        await _context.SaveChangesAsync();

        TempData["Mensaje"] = agente.EsResponsable
            ? $"{agente.Usuario.Nombre} ahora es responsable: puede asignar tickets a otros agentes."
            : $"{agente.Usuario.Nombre} ya no es responsable del área.";

        return RedirectToAction(nameof(Edit), new { id = agente.AreaServicioId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuitarAgente(int agenteId)
    {
        var agente = await AgenteAsync(agenteId);

        if (agente == null || !agente.Activo)
            return NotFound();

        agente.Activo = false;
        agente.EsResponsable = false;

        // Sus tickets abiertos quedan asignados; se avisa para que el responsable los reasigne
        var pendientes = await _context.Tickets.CountAsync(x =>
            x.AsignadoUsuarioId == agente.UsuarioId
            && x.CategoriaTicket.AreaServicioId == agente.AreaServicioId
            && Services.Tickets.TicketEstados.Abiertos.Contains(x.EstadoTicket.Nombre));

        _auditoria.Registrar(
            AccionesAuditoria.AreaAgente,
            $"{agente.Usuario.Nombre} ya no es agente de «{agente.AreaServicio.Nombre}».",
            "Area", agente.AreaServicioId,
            pendientes > 0 ? $"Tenía {pendientes} ticket(s) abiertos asignados." : null);

        await _context.SaveChangesAsync();

        TempData["Mensaje"] = pendientes > 0
            ? $"{agente.Usuario.Nombre} ya no atiende el área. Tiene {pendientes} ticket(s) abiertos: reasígnelos desde la bandeja."
            : $"{agente.Usuario.Nombre} ya no atiende el área.";

        return RedirectToAction(nameof(Edit), new { id = agente.AreaServicioId });
    }

    // ============================
    // AUXILIARES
    // ============================

    private Task<AgenteArea?> AgenteAsync(int agenteId) =>
        _context.AgentesArea
            .Include(x => x.Usuario)
            .Include(x => x.AreaServicio)
            .FirstOrDefaultAsync(x => x.Id == agenteId);

    private async Task CargarAgentesAsync(AreaServicioEditViewModel model)
    {
        model.Agentes = await _context.AgentesArea
            .AsNoTracking()
            .Include(x => x.Usuario).ThenInclude(x => x.Departamento)
            .Where(x => x.AreaServicioId == model.Id && x.Activo)
            .OrderByDescending(x => x.EsResponsable).ThenBy(x => x.Usuario.Nombre)
            .ToListAsync();

        var actuales = model.Agentes.Select(x => x.UsuarioId).ToList();

        model.Candidatos = await _context.Usuarios
            .Where(x => x.Activo && !actuales.Contains(x.Id))
            .OrderBy(x => x.Nombre)
            .Select(x => new SelectListItem($"{x.Nombre} · {x.Correo}", x.Id.ToString()))
            .ToListAsync();
    }
}
