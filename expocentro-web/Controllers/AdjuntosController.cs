using System.Security.Cryptography;
using Expocentro.Web.Data;
using Expocentro.Web.Models;
using Expocentro.Web.Seguridad;
using Expocentro.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Expocentro.Web.Controllers;

/// <summary>
/// Archivos adjuntos de una solicitud. Pueden subir, ver y descargar
/// el solicitante (dueño) y Coordinación; nadie más.
/// </summary>
public class AdjuntosController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly AuditoriaService _auditoria;

    public AdjuntosController(ApplicationDbContext context, AuditoriaService auditoria)
    {
        _context = context;
        _auditoria = auditoria;
    }

    // ============================
    // SUBIR
    // ============================

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(ValidadorArchivos.LimitePeticionBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = ValidadorArchivos.LimitePeticionBytes)]
    public async Task<IActionResult> Subir(int solicitudId, IFormFile? archivo)
    {
        var solicitud = await SolicitudAccesibleAsync(solicitudId);

        if (solicitud == null)
            return NotFound();

        if (!AdjuntoListas.AceptaAdjuntos(solicitud.Estado.Nombre))
            return Volver(solicitud, error: "No se pueden adjuntar archivos a una solicitud cancelada o rechazada.");

        if (archivo == null)
            return Volver(solicitud, error: "Seleccione un archivo.");

        var cantidad = await _context.AdjuntosSolicitud.CountAsync(x => x.SolicitudEventoId == solicitudId);

        if (cantidad >= ValidadorArchivos.MaximoPorSolicitud)
            return Volver(solicitud, error: $"La solicitud ya tiene el máximo de {ValidadorArchivos.MaximoPorSolicitud} archivos.");

        await using var memoria = new MemoryStream();

        // Nunca leer más del máximo, aunque el navegador mienta sobre el tamaño
        await using (var origen = archivo.OpenReadStream())
        {
            await origen.CopyToAsync(memoria);
        }

        memoria.Position = 0;

        var validacion = ValidadorArchivos.Validar(archivo.FileName, memoria.Length, memoria);

        if (!validacion.EsValido)
            return Volver(solicitud, error: validacion.Error);

        var contenido = memoria.ToArray();
        var hash = Convert.ToHexStringLower(SHA256.HashData(contenido));

        if (await _context.AdjuntosSolicitud.AnyAsync(x =>
                x.SolicitudEventoId == solicitudId && x.HashSha256 == hash))
        {
            return Volver(solicitud, error: "Ese archivo ya está adjunto a la solicitud.");
        }

        var adjunto = new AdjuntoSolicitud
        {
            SolicitudEventoId = solicitudId,
            NombreArchivo = validacion.NombreSeguro!,
            TipoContenido = validacion.TipoContenido!,
            TamanoBytes = contenido.LongLength,
            Contenido = contenido,
            HashSha256 = hash,
            SubidoPorUsuarioId = User.ObtenerUsuarioId(),
            FechaSubida = DateTimeOffset.UtcNow
        };

        _context.AdjuntosSolicitud.Add(adjunto);

        _auditoria.Registrar(
            AccionesAuditoria.AdjuntoSubir,
            $"Archivo «{adjunto.NombreArchivo}» adjuntado a {AuditoriaService.Ref(solicitud)}.",
            "Solicitud", solicitud.Id,
            $"Tipo: {adjunto.TipoContenido} · Tamaño: {adjunto.TamanoBytes / 1024.0:0.#} KB · SHA-256: {hash[..12]}…");

        await _context.SaveChangesAsync();

        return Volver(solicitud, mensaje: $"Archivo «{adjunto.NombreArchivo}» adjuntado.");
    }

    // ============================
    // DESCARGAR
    // ============================

    [HttpGet]
    public async Task<IActionResult> Descargar(int id)
    {
        var adjunto = await _context.AdjuntosSolicitud
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.NombreArchivo,
                x.TipoContenido,
                x.Contenido,
                x.SolicitudEvento.SolicitanteUsuarioId
            })
            .FirstOrDefaultAsync();

        // Mismo 404 si no existe o si no es suyo: no revela que el archivo existe
        if (adjunto == null || !PuedeAcceder(adjunto.SolicitanteUsuarioId))
            return NotFound();

        // Siempre como descarga (Content-Disposition: attachment), nunca para mostrar en línea
        return File(adjunto.Contenido, adjunto.TipoContenido, adjunto.NombreArchivo);
    }

    // ============================
    // ELIMINAR
    // ============================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int id)
    {
        var adjunto = await _context.AdjuntosSolicitud
            .Include(x => x.SolicitudEvento)
                .ThenInclude(x => x.Estado)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (adjunto == null || !PuedeAcceder(adjunto.SolicitudEvento.SolicitanteUsuarioId))
            return NotFound();

        var solicitud = adjunto.SolicitudEvento;

        var esQuienSubio = adjunto.SubidoPorUsuarioId == User.ObtenerUsuarioId();

        if (!AdjuntoListas.AceptaAdjuntos(solicitud.Estado.Nombre)
            || !(esQuienSubio || User.EsCoordinador()))
        {
            return Volver(solicitud, error: "No puede eliminar este archivo.");
        }

        _context.AdjuntosSolicitud.Remove(adjunto);

        _auditoria.Registrar(
            AccionesAuditoria.AdjuntoEliminar,
            $"Archivo «{adjunto.NombreArchivo}» eliminado de {AuditoriaService.Ref(solicitud)}.",
            "Solicitud", solicitud.Id);

        await _context.SaveChangesAsync();

        return Volver(solicitud, mensaje: $"Archivo «{adjunto.NombreArchivo}» eliminado.");
    }

    // ============================
    // AUXILIARES
    // ============================

    /// <summary>El solicitante de la solicitud o Coordinación.</summary>
    private bool PuedeAcceder(int solicitanteUsuarioId) =>
        solicitanteUsuarioId == User.ObtenerUsuarioId() || User.EsCoordinador();

    private async Task<SolicitudEvento?> SolicitudAccesibleAsync(int solicitudId)
    {
        var solicitud = await _context.SolicitudesEvento
            .Include(x => x.Estado)
            .FirstOrDefaultAsync(x => x.Id == solicitudId);

        return solicitud != null && PuedeAcceder(solicitud.SolicitanteUsuarioId)
            ? solicitud
            : null;
    }

    /// <summary>Vuelve al detalle desde donde se trabajó: el propio (solicitante) o el de Coordinación.</summary>
    private IActionResult Volver(SolicitudEvento solicitud, string? mensaje = null, string? error = null)
    {
        if (mensaje != null) TempData["Mensaje"] = mensaje;
        if (error != null) TempData["Error"] = error;

        var esPropia = solicitud.SolicitanteUsuarioId == User.ObtenerUsuarioId();

        return esPropia && solicitud.TipoEvento == TipoEvento.Interno
            ? RedirectToAction(nameof(SolicitudesController.Details), "Solicitudes", new { id = solicitud.Id })
            : RedirectToAction(nameof(CoordinacionController.Details), "Coordinacion", new { id = solicitud.Id });
    }
}
