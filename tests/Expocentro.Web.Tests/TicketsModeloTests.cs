using Expocentro.Web.Data;
using Expocentro.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Expocentro.Web.Tests;

/// <summary>
/// Datos iniciales y relaciones del módulo de tickets
/// (áreas, categorías, prioridades y estados de ApplicationDbContext).
/// </summary>
public class TicketsModeloTests : IDisposable
{
    private readonly ApplicationDbContext _context;

    public TicketsModeloTests()
    {
        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"tickets-{Guid.NewGuid()}")
            .Options;

        _context = new ApplicationDbContext(opciones);
        _context.Database.EnsureCreated();
    }

    public void Dispose() => _context.Dispose();

    [Fact]
    public void Existen_las_areas_TI_Marketing_y_Servicios_Generales()
    {
        var prefijos = _context.AreasServicio.Select(x => x.Prefijo).OrderBy(x => x).ToList();

        Assert.Equal(new[] { "MKT", "SG", "TI" }, prefijos);
    }

    [Fact]
    public void Cada_area_tiene_categorias_y_una_categoria_Otro()
    {
        var areas = _context.AreasServicio.Include(x => x.Categorias).ToList();

        Assert.All(areas, a =>
        {
            Assert.True(a.Categorias.Count >= 2);
            Assert.Contains(a.Categorias, c => c.Nombre == "Otro");
        });
    }

    [Fact]
    public void Las_prioridades_mas_altas_tienen_menos_horas_de_respuesta()
    {
        var horas = _context.PrioridadesTicket.OrderBy(x => x.Orden).Select(x => x.HorasRespuesta).ToList();

        Assert.Equal(horas.OrderByDescending(x => x), horas);
        Assert.All(horas, h => Assert.True(h > 0));
    }

    [Fact]
    public void Solo_Cerrado_y_Cancelado_son_estados_finales()
    {
        var finales = _context.EstadosTicket.Where(x => x.EsFinal).Select(x => x.Nombre).OrderBy(x => x).ToList();

        Assert.Equal(new[] { "Cancelado", "Cerrado" }, finales);
    }

    [Fact]
    public void Un_ticket_puede_ligarse_opcionalmente_a_un_evento()
    {
        var evento = new SolicitudEvento
        {
            Codigo = "EV-PRUEBA",
            NombreEvento = "Evento de prueba",
            SalonId = 2,
            SolicitanteUsuarioId = 1,
            ResponsableUsuarioId = 1,
            DepartamentoCargoId = 1,
            EstadoId = 4,
            FechaHoraInicio = new DateTime(2027, 3, 10, 9, 0, 0),
            FechaHoraFin = new DateTime(2027, 3, 10, 12, 0, 0)
        };

        var ahora = DateTimeOffset.UtcNow;

        _context.Tickets.AddRange(
            new Ticket
            {
                Codigo = "MKT-2027-0001", Titulo = "Arte para el evento", Descripcion = "Banner y post.",
                CategoriaTicketId = 9, PrioridadTicketId = 2, EstadoTicketId = 1,
                SolicitanteUsuarioId = 1, DepartamentoId = 1,
                SolicitudEvento = evento, FechaCreacion = ahora, FechaLimite = ahora.AddHours(24)
            },
            new Ticket
            {
                Codigo = "TI-2027-0001", Titulo = "No imprime", Descripcion = "La impresora del 2.º piso.",
                CategoriaTicketId = 2, PrioridadTicketId = 3, EstadoTicketId = 1,
                SolicitanteUsuarioId = 1, DepartamentoId = 1,
                FechaCreacion = ahora, FechaLimite = ahora.AddHours(8)
            });

        _context.SaveChanges();

        var conEvento = _context.Tickets.Include(x => x.CategoriaTicket.AreaServicio)
            .Single(x => x.Codigo == "MKT-2027-0001");
        var sinEvento = _context.Tickets.Single(x => x.Codigo == "TI-2027-0001");

        Assert.Equal(evento.Id, conEvento.SolicitudEventoId);
        Assert.Equal("MKT", conEvento.CategoriaTicket.AreaServicio.Prefijo);
        Assert.Null(sinEvento.SolicitudEventoId);
        Assert.Single(_context.SolicitudesEvento.Include(x => x.Tickets).Single(x => x.Id == evento.Id).Tickets);
    }
}
