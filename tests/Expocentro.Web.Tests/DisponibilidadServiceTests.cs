using Expocentro.Web.Data;
using Expocentro.Web.Models;
using Expocentro.Web.Services;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;

namespace Expocentro.Web.Tests;

/// <summary>
/// Reglas de disponibilidad de salones (DisponibilidadService):
/// choques de horario, salones combinados y aforo.
/// Usa los salones y estados iniciales de ApplicationDbContext.
/// </summary>
public class DisponibilidadServiceTests : IDisposable
{
    // Salones de los datos iniciales
    private const int LosZorzales = 2;          // capacidad 150
    private const int SalaRafaelPastor = 3;     // capacidad por definir
    private const int Forjadores1 = 8;          // parte de Forjadores Completo
    private const int Forjadores2 = 9;          // parte de Forjadores Completo
    private const int ForjadoresCompleto = 18;  // salón combinado

    private static readonly DateTime Inicio = new(2027, 3, 10, 9, 0, 0);
    private static readonly DateTime Fin = new(2027, 3, 10, 12, 0, 0);

    private readonly ApplicationDbContext _context;
    private readonly DisponibilidadService _servicio;

    public DisponibilidadServiceTests()
    {
        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"disponibilidad-{Guid.NewGuid()}")
            .Options;

        _context = new ApplicationDbContext(opciones);
        _context.Database.EnsureCreated(); // carga salones, estados y usuarios iniciales

        _servicio = new DisponibilidadService(_context);
    }

    public void Dispose() => _context.Dispose();

    private SolicitudEvento AgregarEvento(
        int salonId, string estado, DateTime inicio, DateTime fin, string nombre = "Evento existente")
    {
        var evento = new SolicitudEvento
        {
            Codigo = $"EV-TEST-{Guid.NewGuid():N}"[..14],
            NombreEvento = nombre,
            TipoEvento = TipoEvento.Interno,
            FechaHoraInicio = inicio,
            FechaHoraFin = fin,
            CantidadPersonas = 20,
            SolicitanteUsuarioId = 1,
            SalonId = salonId,
            DepartamentoCargoId = 1,
            EstadoId = _context.EstadosSolicitud.Single(x => x.Nombre == estado).Id,
            FechaCreacion = DateTimeOffset.UtcNow
        };

        _context.SolicitudesEvento.Add(evento);
        _context.SaveChanges();
        return evento;
    }

    [Fact(DisplayName = "Rechaza una reserva cuando el salón ya está aprobado en ese horario")]
    public async Task Rechaza_reserva_si_el_salon_esta_aprobado()
    {
        AgregarEvento(LosZorzales, Estados.Aprobada, Inicio, Fin);
        var modelState = new ModelStateDictionary();

        var resultado = await _servicio.ValidarAsync(
            modelState, LosZorzales, Inicio.AddHours(1), Fin.AddHours(1), cantidadPersonas: 30);

        Assert.True(resultado.HayConflictoConfirmado);
        Assert.False(modelState.IsValid);
        Assert.Contains(modelState[string.Empty]!.Errors,
            e => e.ErrorMessage.StartsWith("El salón ya está reservado"));
    }

    [Fact(DisplayName = "Permite reservar con advertencia si solo hay una solicitud en trámite")]
    public async Task Solicitud_en_tramite_solo_advierte()
    {
        AgregarEvento(LosZorzales, Estados.Enviada, Inicio, Fin);
        var modelState = new ModelStateDictionary();

        var resultado = await _servicio.ValidarAsync(
            modelState, LosZorzales, Inicio, Fin, cantidadPersonas: 30);

        Assert.True(modelState.IsValid);
        Assert.False(resultado.HayConflictoConfirmado);
        Assert.Single(resultado.Pendientes);
    }

    [Fact(DisplayName = "Un evento que empieza justo cuando otro termina no choca")]
    public async Task Eventos_contiguos_no_chocan()
    {
        AgregarEvento(LosZorzales, Estados.Aprobada, Inicio, Fin);

        var resultado = await _servicio.VerificarAsync(LosZorzales, Fin, Fin.AddHours(2));

        Assert.Empty(resultado.Conflictos);
    }

    [Fact(DisplayName = "Los eventos cancelados y rechazados liberan el salón")]
    public async Task Cancelados_y_rechazados_liberan_el_salon()
    {
        AgregarEvento(LosZorzales, Estados.Cancelada, Inicio, Fin);
        AgregarEvento(LosZorzales, Estados.Rechazada, Inicio, Fin);

        var resultado = await _servicio.VerificarAsync(LosZorzales, Inicio, Fin);

        Assert.Empty(resultado.Conflictos);
    }

    [Fact(DisplayName = "Una parte reservada bloquea el salón combinado")]
    public async Task Parte_reservada_bloquea_salon_combinado()
    {
        AgregarEvento(Forjadores1, Estados.Aprobada, Inicio, Fin);
        var modelState = new ModelStateDictionary();

        var resultado = await _servicio.ValidarAsync(
            modelState, ForjadoresCompleto, Inicio, Fin, cantidadPersonas: 30);

        var conflicto = Assert.Single(resultado.Confirmados);
        Assert.Equal("Salon Forjadores 1", conflicto.Salon);
        Assert.Contains(modelState[string.Empty]!.Errors,
            e => e.ErrorMessage.Contains("\"Salon Forjadores 1\" está reservado"));
    }

    [Fact(DisplayName = "El salón combinado reservado bloquea todas sus partes")]
    public async Task Salon_combinado_bloquea_sus_partes()
    {
        AgregarEvento(ForjadoresCompleto, Estados.Aprobada, Inicio, Fin);

        var resultado = await _servicio.VerificarAsync(Forjadores2, Inicio, Fin);

        Assert.True(resultado.HayConflictoConfirmado);
    }

    [Fact(DisplayName = "Las partes de un salón combinado no chocan entre sí")]
    public async Task Partes_hermanas_no_chocan()
    {
        AgregarEvento(Forjadores1, Estados.Aprobada, Inicio, Fin);

        var resultado = await _servicio.VerificarAsync(Forjadores2, Inicio, Fin);

        Assert.Empty(resultado.Conflictos);
    }

    [Fact(DisplayName = "Rechaza una cantidad de personas mayor que la capacidad del salón")]
    public async Task Rechaza_si_excede_la_capacidad()
    {
        var modelState = new ModelStateDictionary();

        await _servicio.ValidarAsync(
            modelState, LosZorzales, Inicio, Fin, cantidadPersonas: 151);

        Assert.False(modelState.IsValid);
        Assert.True(modelState.ContainsKey("CantidadPersonas"));
    }

    [Fact(DisplayName = "No valida el aforo si la capacidad del salón está por definir")]
    public async Task Capacidad_por_definir_no_valida_aforo()
    {
        var modelState = new ModelStateDictionary();

        var resultado = await _servicio.ValidarAsync(
            modelState, SalaRafaelPastor, Inicio, Fin, cantidadPersonas: 1000);

        Assert.Null(resultado.CapacidadMaxima);
        Assert.True(modelState.IsValid);
    }

    [Fact(DisplayName = "Una solicitud no choca consigo misma al editarla")]
    public async Task Solicitud_no_choca_consigo_misma()
    {
        var propia = AgregarEvento(LosZorzales, Estados.Aprobada, Inicio, Fin);

        var resultado = await _servicio.VerificarAsync(
            LosZorzales, Inicio, Fin, excluirSolicitudId: propia.Id);

        Assert.Empty(resultado.Conflictos);
    }
}
