using Expocentro.Web.Data;
using Expocentro.Web.Seguridad;
using Expocentro.Web.Services;
using Expocentro.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Expocentro.Web.Controllers;

/// <summary>
/// Consulta de la bitácora de auditoría (solo lectura, solo administradores).
/// </summary>
[Authorize(Policy = Politicas.Administracion)]
public class AuditoriaController : Controller
{
    // Honduras: UTC-6 sin horario de verano (igual que Services/Fechas)
    private static readonly TimeSpan OffsetHonduras = TimeSpan.FromHours(-6);

    private readonly ApplicationDbContext _context;

    public AuditoriaController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(AuditoriaViewModel filtros)
    {
        var query = _context.RegistrosAuditoria.AsNoTracking();

        if (!string.IsNullOrEmpty(filtros.Categoria)
            && AccionesAuditoria.Categorias.ContainsKey(filtros.Categoria))
        {
            var prefijo = filtros.Categoria + ".";
            query = query.Where(x => x.Accion.StartsWith(prefijo));
        }

        if (!string.IsNullOrWhiteSpace(filtros.Texto))
        {
            var patron = $"%{filtros.Texto.Trim()}%";

            query = query.Where(x =>
                EF.Functions.ILike(x.UsuarioNombre, patron)
                || (x.UsuarioCorreo != null && EF.Functions.ILike(x.UsuarioCorreo, patron))
                || EF.Functions.ILike(x.Descripcion, patron)
                || (x.Detalle != null && EF.Functions.ILike(x.Detalle, patron))
                || (x.DireccionIp != null && EF.Functions.ILike(x.DireccionIp, patron)));
        }

        // Las fechas del filtro son días en hora de Honduras; la columna está en UTC
        if (filtros.Desde.HasValue)
        {
            var desde = InicioDelDiaUtc(filtros.Desde.Value);
            query = query.Where(x => x.Fecha >= desde);
        }

        if (filtros.Hasta.HasValue)
        {
            var hasta = InicioDelDiaUtc(filtros.Hasta.Value.AddDays(1));
            query = query.Where(x => x.Fecha < hasta);
        }

        if (!string.IsNullOrEmpty(filtros.Entidad) && filtros.EntidadId.HasValue)
        {
            query = query.Where(x =>
                x.Entidad == filtros.Entidad && x.EntidadId == filtros.EntidadId);
        }

        filtros.Total = await query.CountAsync();
        filtros.Pagina = Math.Clamp(filtros.Pagina, 1, filtros.TotalPaginas);

        filtros.Registros = await query
            .OrderByDescending(x => x.Fecha)
            .ThenByDescending(x => x.Id)
            .Skip((filtros.Pagina - 1) * AuditoriaViewModel.TamanoPagina)
            .Take(AuditoriaViewModel.TamanoPagina)
            .ToListAsync();

        return View(filtros);
    }

    private static DateTimeOffset InicioDelDiaUtc(DateOnly dia) =>
        new DateTimeOffset(dia.ToDateTime(TimeOnly.MinValue), OffsetHonduras)
            .ToUniversalTime();
}
