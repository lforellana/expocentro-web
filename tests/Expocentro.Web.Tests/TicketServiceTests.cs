using System.Security.Claims;
using Expocentro.Web.Data;
using Expocentro.Web.Models;
using Expocentro.Web.Seguridad;
using Expocentro.Web.Services.Tickets;
using Microsoft.EntityFrameworkCore;

namespace Expocentro.Web.Tests;

/// <summary>
/// Reglas de TicketService: código correlativo por área y año, cambios de
/// estado con historial y quién puede ver cada ticket.
/// </summary>
public class TicketServiceTests : IDisposable
{
    // Datos iniciales: categoría 2 = TI · Impresoras, 9 = Marketing · Diseño gráfico
    private const int CategoriaTi = 2;
    private const int CategoriaMarketing = 9;
    private const int AreaTi = 1;

    private const int Solicitante = 1;   // Usuario Demo
    private const int Agente = 2;        // Coordinador Demo (agente de TI en las pruebas)
    private const int Admin = 3;         // Administrador Demo

    private readonly ApplicationDbContext _context;
    private readonly TicketService _servicio;

    public TicketServiceTests()
    {
        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"ticket-servicio-{Guid.NewGuid()}")
            .Options;

        _context = new ApplicationDbContext(opciones);
        _context.Database.EnsureCreated();

        _servicio = new TicketService(_context);
    }

    public void Dispose() => _context.Dispose();

    private Ticket AgregarTicket(string codigo, int categoriaId = CategoriaTi, int solicitanteId = Solicitante)
    {
        var ahora = DateTimeOffset.UtcNow;

        var ticket = new Ticket
        {
            Codigo = codigo,
            Titulo = $"Ticket {codigo}",
            Descripcion = "Descripción de prueba.",
            CategoriaTicketId = categoriaId,
            PrioridadTicketId = 2,
            EstadoTicketId = 1,
            SolicitanteUsuarioId = solicitanteId,
            DepartamentoId = 1,
            FechaCreacion = ahora,
            FechaLimite = ahora.AddHours(24)
        };

        _context.Tickets.Add(ticket);
        _context.SaveChanges();
        return ticket;
    }

    private static ClaimsPrincipal Usuario(int id, string rol = Roles.Solicitante) =>
        new(new ClaimsIdentity(new[]
        {
            new Claim(ExpocentroClaims.UsuarioId, id.ToString()),
            new Claim(ClaimTypes.Role, rol)
        }, "Pruebas"));

    private void HacerAgente(int usuarioId, int areaId, bool activo = true)
    {
        _context.AgentesArea.Add(new AgenteArea
        {
            UsuarioId = usuarioId,
            AreaServicioId = areaId,
            Activo = activo,
            FechaAsignacion = DateTimeOffset.UtcNow
        });
        _context.SaveChanges();
    }

    // ---------- Código correlativo ----------

    [Fact]
    public async Task El_primer_ticket_del_area_en_el_anio_es_el_0001()
    {
        Assert.Equal("TI-2026-0001", await _servicio.SiguienteCodigoAsync("TI", 2026));
    }

    [Fact]
    public async Task El_codigo_continua_desde_el_ultimo_del_area_y_anio()
    {
        AgregarTicket("TI-2026-0001");
        AgregarTicket("TI-2026-0007");

        Assert.Equal("TI-2026-0008", await _servicio.SiguienteCodigoAsync("TI", 2026));
    }

    [Fact]
    public async Task Cada_area_y_cada_anio_llevan_su_propio_correlativo()
    {
        AgregarTicket("TI-2026-0003");
        AgregarTicket("MKT-2026-0005", CategoriaMarketing);

        Assert.Equal("MKT-2026-0006", await _servicio.SiguienteCodigoAsync("MKT", 2026));
        Assert.Equal("TI-2027-0001", await _servicio.SiguienteCodigoAsync("TI", 2027));
    }

    // ---------- Cambios de estado ----------

    [Fact]
    public async Task Cambiar_estado_agrega_el_historial_con_usuario_y_comentario()
    {
        var ticket = AgregarTicket("TI-2026-0001");

        await _servicio.CambiarEstadoAsync(ticket, TicketEstados.EnProceso, Agente, "  Revisando el equipo  ");
        await _context.SaveChangesAsync();

        var historial = Assert.Single(_context.HistorialEstadosTicket.Where(x => x.TicketId == ticket.Id));
        Assert.Equal(Agente, historial.UsuarioId);
        Assert.Equal("Revisando el equipo", historial.Comentario);
        Assert.Equal(TicketEstados.EnProceso, ticket.EstadoTicket.Nombre);
    }

    [Fact]
    public async Task Resolver_guarda_la_fecha_y_reabrir_la_borra()
    {
        var ticket = AgregarTicket("TI-2026-0001");

        await _servicio.CambiarEstadoAsync(ticket, TicketEstados.Resuelto, Agente, null);
        Assert.NotNull(ticket.FechaResolucion);
        Assert.Null(ticket.FechaCierre);

        await _servicio.CambiarEstadoAsync(ticket, TicketEstados.EnProceso, Solicitante, "No quedó resuelto.");
        Assert.Null(ticket.FechaResolucion);
    }

    [Fact]
    public async Task Cancelar_o_cerrar_guarda_la_fecha_de_cierre()
    {
        var ticket = AgregarTicket("TI-2026-0001");

        await _servicio.CambiarEstadoAsync(ticket, TicketEstados.Cancelado, Solicitante, null);

        Assert.NotNull(ticket.FechaCierre);
        Assert.True(TicketEstados.EsFinal(ticket.EstadoTicket.Nombre));
        Assert.False(TicketEstados.Cancelable(ticket.EstadoTicket.Nombre));
    }

    // ---------- Quién ve cada ticket ----------

    [Fact]
    public async Task El_solicitante_solo_ve_sus_propios_tickets()
    {
        AgregarTicket("TI-2026-0001", solicitanteId: Solicitante);
        AgregarTicket("TI-2026-0002", solicitanteId: Admin);

        var visibles = await _servicio.VisiblesAsync(Usuario(Solicitante));

        Assert.Equal(new[] { "TI-2026-0001" }, visibles.Select(x => x.Codigo).ToArray());
    }

    [Fact]
    public async Task El_agente_ve_los_tickets_de_su_area_y_no_los_de_otras()
    {
        AgregarTicket("TI-2026-0001");
        AgregarTicket("MKT-2026-0001", CategoriaMarketing);
        HacerAgente(Agente, AreaTi);

        var visibles = await _servicio.VisiblesAsync(Usuario(Agente, Roles.Coordinador));

        Assert.Equal(new[] { "TI-2026-0001" }, visibles.Select(x => x.Codigo).ToArray());
    }

    [Fact]
    public async Task Un_agente_inactivo_ya_no_ve_los_tickets_del_area()
    {
        AgregarTicket("TI-2026-0001");
        HacerAgente(Agente, AreaTi, activo: false);

        var visibles = await _servicio.VisiblesAsync(Usuario(Agente));

        Assert.Empty(visibles);
    }

    [Fact]
    public async Task El_administrador_ve_todos_los_tickets()
    {
        AgregarTicket("TI-2026-0001");
        AgregarTicket("MKT-2026-0001", CategoriaMarketing);

        var visibles = await _servicio.VisiblesAsync(Usuario(Admin, Roles.Administrador));

        Assert.Equal(2, visibles.Count());
    }
}
