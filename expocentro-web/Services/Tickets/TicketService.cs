using System.Security.Claims;
using Expocentro.Web.Data;
using Expocentro.Web.Models;
using Expocentro.Web.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace Expocentro.Web.Services.Tickets;

/// <summary>
/// Reglas comunes de los tickets: código correlativo, cambios de estado con
/// historial y quién puede ver un ticket.
/// </summary>
public class TicketService
{
    private readonly ApplicationDbContext _context;

    public TicketService(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Siguiente código del área en el año: TI-2026-0001, TI-2026-0002…
    /// El índice único de Codigo evita duplicados si dos se crean a la vez.
    /// </summary>
    public async Task<string> SiguienteCodigoAsync(string prefijo, int anio)
    {
        var inicio = $"{prefijo}-{anio}-";

        var codigos = await _context.Tickets
            .Where(x => x.Codigo.StartsWith(inicio))
            .Select(x => x.Codigo)
            .ToListAsync();

        var ultimo = codigos
            .Select(c => int.TryParse(c[inicio.Length..], out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();

        return $"{inicio}{ultimo + 1:0000}";
    }

    /// <summary>
    /// Cambia el estado, registra el historial y actualiza las fechas de
    /// resolución y cierre. No llama SaveChanges.
    /// </summary>
    public async Task CambiarEstadoAsync(Ticket ticket, string nuevoEstado, int usuarioId, string? comentario)
    {
        var estado = await _context.EstadosTicket.FirstAsync(x => x.Nombre == nuevoEstado);
        var ahora = DateTimeOffset.UtcNow;

        ticket.EstadoTicketId = estado.Id;
        ticket.EstadoTicket = estado;

        if (nuevoEstado == TicketEstados.Resuelto)
            ticket.FechaResolucion = ahora;
        else if (TicketEstados.Abiertos.Contains(nuevoEstado))
            ticket.FechaResolucion = null; // reabierto

        ticket.FechaCierre = estado.EsFinal ? ahora : null;

        ticket.HistorialEstados.Add(new HistorialEstadoTicket
        {
            EstadoTicketId = estado.Id,
            UsuarioId = usuarioId,
            Fecha = ahora,
            Comentario = string.IsNullOrWhiteSpace(comentario) ? null : comentario.Trim()
        });
    }

    /// <summary>Áreas que atiende el usuario como agente activo.</summary>
    public Task<List<int>> AreasDelAgenteAsync(int usuarioId) =>
        _context.AgentesArea
            .Where(x => x.UsuarioId == usuarioId && x.Activo)
            .Select(x => x.AreaServicioId)
            .ToListAsync();

    /// <summary>
    /// Tickets que el usuario puede ver: los suyos, los de las áreas que
    /// atiende y, si es Administrador, todos. Lo demás responde 404.
    /// </summary>
    public async Task<IQueryable<Ticket>> VisiblesAsync(ClaimsPrincipal usuario)
    {
        if (usuario.EsAdministrador())
            return _context.Tickets;

        var usuarioId = usuario.ObtenerUsuarioId();
        var areas = await AreasDelAgenteAsync(usuarioId);

        return _context.Tickets.Where(x =>
            x.SolicitanteUsuarioId == usuarioId
            || areas.Contains(x.CategoriaTicket.AreaServicioId));
    }

    public static string Ref(Ticket ticket) => $"{ticket.Codigo} «{ticket.Titulo}»";
}
