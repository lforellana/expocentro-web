using System.Security.Claims;
using Expocentro.Web.Data;
using Expocentro.Web.Seguridad;
using Expocentro.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Expocentro.Web.Services;

public static class AdjuntoListas
{
    /// <summary>La solicitud acepta cambios en sus adjuntos (no cancelada ni rechazada).</summary>
    public static bool AceptaAdjuntos(string estado) =>
        estado is not (Estados.Cancelada or Estados.Rechazada);

    /// <summary>
    /// Arma la sección de adjuntos de una solicitud sin cargar el contenido
    /// de los archivos.
    /// </summary>
    public static async Task<AdjuntosViewModel> AdjuntosAsync(
        this ApplicationDbContext context,
        int solicitudId,
        string estado,
        ClaimsPrincipal usuario)
    {
        var adjuntos = await context.AdjuntosSolicitud
            .AsNoTracking()
            .Where(x => x.SolicitudEventoId == solicitudId)
            .OrderBy(x => x.FechaSubida)
            .Select(x => new AdjuntoResumen(
                x.Id,
                x.NombreArchivo,
                x.TipoContenido,
                x.TamanoBytes,
                x.SubidoPorUsuario.Nombre,
                x.SubidoPorUsuarioId,
                x.FechaSubida))
            .ToListAsync();

        var abierta = AceptaAdjuntos(estado);

        return new AdjuntosViewModel
        {
            SolicitudId = solicitudId,
            Adjuntos = adjuntos,
            SolicitudAbierta = abierta,
            PuedeSubir = abierta && adjuntos.Count < ValidadorArchivos.MaximoPorSolicitud,
            UsuarioActualId = usuario.ObtenerUsuarioId(),
            EsCoordinacion = usuario.EsCoordinador()
        };
    }
}
