using System.Security.Claims;
using Expocentro.Web.Data;
using Expocentro.Web.Models;
using Expocentro.Web.Seguridad;
using Expocentro.Web.Services.Tickets;
using Microsoft.EntityFrameworkCore;

namespace Expocentro.Web.Tests;

/// <summary>
/// Reglas de gestión de tickets: a qué estado puede pasar un agente,
/// cuándo se exige comentario y quién puede asignar a quién.
/// </summary>
public class TicketReglasTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly TicketService _servicio;

    public TicketReglasTests()
    {
        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"ticket-reglas-{Guid.NewGuid()}")
            .Options;

        _context = new ApplicationDbContext(opciones);
        _context.Database.EnsureCreated();
        _servicio = new TicketService(_context);
    }

    public void Dispose() => _context.Dispose();

    private static ClaimsPrincipal Usuario(int id, string rol = Roles.Solicitante) =>
        new(new ClaimsIdentity(new[]
        {
            new Claim(ExpocentroClaims.UsuarioId, id.ToString()),
            new Claim(ClaimTypes.Role, rol)
        }, "Pruebas"));

    // ---------- Estados ----------

    [Fact]
    public void Un_ticket_nuevo_puede_trabajarse_ponerse_en_espera_resolverse_o_cancelarse()
    {
        Assert.Equal(
            new[] { TicketEstados.EnProceso, TicketEstados.EnEspera, TicketEstados.Resuelto, TicketEstados.Cancelado },
            TicketEstados.SiguientesParaAgente(TicketEstados.Nuevo));
    }

    [Fact]
    public void Un_ticket_resuelto_solo_puede_cerrarse_o_reabrirse()
    {
        Assert.Equal(
            new[] { TicketEstados.Cerrado, TicketEstados.EnProceso },
            TicketEstados.SiguientesParaAgente(TicketEstados.Resuelto));
    }

    [Fact]
    public void Los_tickets_cerrados_y_cancelados_ya_no_cambian()
    {
        Assert.Empty(TicketEstados.SiguientesParaAgente(TicketEstados.Cerrado));
        Assert.Empty(TicketEstados.SiguientesParaAgente(TicketEstados.Cancelado));
    }

    [Fact]
    public void Ningun_estado_permite_pasar_directo_a_Asignado_ni_volver_a_Nuevo()
    {
        var todos = new[]
        {
            TicketEstados.Nuevo, TicketEstados.Asignado, TicketEstados.EnProceso,
            TicketEstados.EnEspera, TicketEstados.Resuelto
        };

        Assert.All(todos, e =>
        {
            Assert.DoesNotContain(TicketEstados.Asignado, TicketEstados.SiguientesParaAgente(e));
            Assert.DoesNotContain(TicketEstados.Nuevo, TicketEstados.SiguientesParaAgente(e));
        });
    }

    [Fact]
    public void Resolver_cancelar_o_poner_en_espera_exige_comentario()
    {
        Assert.True(TicketEstados.RequiereComentario(TicketEstados.Resuelto));
        Assert.True(TicketEstados.RequiereComentario(TicketEstados.Cancelado));
        Assert.True(TicketEstados.RequiereComentario(TicketEstados.EnEspera));
        Assert.False(TicketEstados.RequiereComentario(TicketEstados.EnProceso));
        Assert.False(TicketEstados.RequiereComentario(TicketEstados.Cerrado));
    }

    // ---------- Asignación ----------

    [Fact]
    public void Un_agente_puede_tomar_un_ticket_sin_asignar_para_si_mismo()
    {
        Assert.True(TicketService.PuedeAsignar(esResponsable: false, asignadoActual: null, usuarioActual: 2, destino: 2));
    }

    [Fact]
    public void Un_agente_no_puede_asignar_a_otro_ni_quitarle_el_ticket_a_un_companero()
    {
        Assert.False(TicketService.PuedeAsignar(esResponsable: false, asignadoActual: null, usuarioActual: 2, destino: 5));
        Assert.False(TicketService.PuedeAsignar(esResponsable: false, asignadoActual: 5, usuarioActual: 2, destino: 2));
    }

    [Fact]
    public void El_responsable_puede_asignar_y_reasignar_a_cualquier_agente()
    {
        Assert.True(TicketService.PuedeAsignar(esResponsable: true, asignadoActual: null, usuarioActual: 2, destino: 5));
        Assert.True(TicketService.PuedeAsignar(esResponsable: true, asignadoActual: 5, usuarioActual: 2, destino: 4));
    }

    [Fact]
    public async Task Solo_el_agente_marcado_como_responsable_es_responsable_del_area()
    {
        _context.AgentesArea.AddRange(
            new AgenteArea { AreaServicioId = 1, UsuarioId = 2, EsResponsable = true, Activo = true },
            new AgenteArea { AreaServicioId = 1, UsuarioId = 4, EsResponsable = false, Activo = true },
            new AgenteArea { AreaServicioId = 2, UsuarioId = 5, EsResponsable = true, Activo = false });
        _context.SaveChanges();

        Assert.True(await _servicio.EsResponsableAsync(Usuario(2), 1));
        Assert.False(await _servicio.EsResponsableAsync(Usuario(4), 1));
        Assert.True(await _servicio.EsAgenteAsync(Usuario(4), 1));
        Assert.False(await _servicio.EsResponsableAsync(Usuario(2), 2));  // responsable de otra área no
        Assert.False(await _servicio.EsResponsableAsync(Usuario(5), 2));  // inactivo no
        Assert.True(await _servicio.EsResponsableAsync(Usuario(3, Roles.Administrador), 2));
    }
}
