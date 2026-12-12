using System.Text;
using Expocentro.Web.Models;
using Expocentro.Web.Services;
using Expocentro.Web.Services.Reportes;
using Expocentro.Web.Services.Tickets;

namespace Expocentro.Web.Tests;

/// <summary>
/// Métrica clave, embudo, período del filtro y archivo CSV de los reportes.
/// </summary>
public class ReportesTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 1, 8, 0, 0, TimeSpan.FromHours(-6));

    private static FilaSolicitudReporte Solicitud(string estado, bool enviada = false, bool revisada = false,
        string? decision = null, TipoEvento tipo = TipoEvento.Interno, int personas = 10, string salon = "Salón A") =>
        new(1, "EV", "Evento", tipo, estado, "TI", salon, T0.DateTime, T0.DateTime.AddHours(2), personas, T0,
            enviada ? T0.AddHours(1) : null,
            revisada ? T0.AddHours(2) : null,
            decision != null ? T0.AddHours(5) : null,
            decision);

    [Fact]
    public void Embudo_de_eventos_cuenta_cada_etapa_y_la_tasa_de_aprobacion()
    {
        var filas = new[]
        {
            Solicitud(Estados.Borrador),
            Solicitud(Estados.Enviada, enviada: true),
            Solicitud(Estados.Rechazada, enviada: true, revisada: true, decision: Estados.Rechazada),
            Solicitud(Estados.Aprobada, enviada: true, revisada: true, decision: Estados.Aprobada),
            // Aprobada y luego cancelada: cuenta en el embudo, no en la ocupación
            Solicitud(Estados.Cancelada, enviada: true, revisada: true, decision: Estados.Aprobada),
            // Externa: no entra al embudo, sí a la ocupación
            Solicitud(Estados.Aprobada, tipo: TipoEvento.Externo, personas: 200, salon: "Salón B")
        };

        var r = ReporteCalculos.Eventos(filas);

        Assert.Equal(new[] { 5, 4, 3, 2 }, r.Embudo.Select(e => e.Cantidad));
        Assert.Equal(80.0, r.Embudo[1].PorcentajeAnterior);   // 4 de 5
        Assert.Equal(40.0, r.Embudo[3].PorcentajeInicio);     // 2 de 5
        Assert.Equal(66.7, r.TasaAprobacion);                 // 2 aprobadas / 3 decididas
        Assert.Equal(4.0, r.HorasRespuestaPromedio);          // envío +1 h → decisión +5 h
        Assert.Equal(210, r.PersonasAprobadas);               // solo las que siguen confirmadas
        Assert.Equal(1, r.ExternosRegistrados);
        Assert.Equal(new[] { ("Salón A", 1, 10), ("Salón B", 1, 200) }, r.PorSalon);
    }

    [Fact]
    public void Sin_datos_los_porcentajes_quedan_vacios_y_no_dividen_entre_cero()
    {
        var r = ReporteCalculos.Eventos([]);

        Assert.All(r.Embudo, e => Assert.Equal(0, e.Cantidad));
        Assert.Null(r.TasaAprobacion);
        Assert.Null(r.Embudo[1].PorcentajeAnterior);
        Assert.Null(r.HorasRespuestaPromedio);
    }

    private static FilaTicketReporte Ticket(string estado, string? asignado = null, double? horasResolucion = null,
        double horasLimite = 24, string area = "TI") =>
        new(1, "TI-1", area, "Impresoras", "Media", estado, "Ventas", asignado, T0, T0.AddHours(horasLimite),
            horasResolucion != null ? T0.AddHours(horasResolucion.Value) : null,
            estado == TicketEstados.Cerrado ? T0.AddHours(48) : null);

    [Fact]
    public void Tickets_resueltos_a_tiempo_es_la_metrica_clave()
    {
        var filas = new[]
        {
            Ticket(TicketEstados.Nuevo),
            Ticket(TicketEstados.EnProceso, asignado: "Ana"),
            Ticket(TicketEstados.Resuelto, asignado: "Ana", horasResolucion: 10),   // a tiempo
            Ticket(TicketEstados.Cerrado, asignado: "Luis", horasResolucion: 30),   // tarde (límite 24 h)
            Ticket(TicketEstados.Cancelado),
        };

        var r = ReporteCalculos.Tickets(filas, ahora: T0.AddDays(3));

        Assert.Equal(new[] { 5, 3, 2, 1 }, r.Embudo.Select(e => e.Cantidad));
        Assert.Equal(50.0, r.PorcentajeATiempo);
        Assert.Equal(1, r.ResueltosATiempo);
        Assert.Equal(20.0, r.HorasResolucionPromedio);
        Assert.Equal(1, r.Cancelados);
        Assert.Equal(2, r.AbiertosVencidos);  // Nuevo y En proceso pasaron su límite
    }

    [Fact]
    public void Periodo_por_defecto_son_los_ultimos_30_dias_y_se_ordena_si_viene_al_reves()
    {
        var p = PeriodoReporte.Crear(null, new DateOnly(2026, 12, 31));
        Assert.Equal(new DateOnly(2026, 12, 2), p.Desde);

        var invertido = PeriodoReporte.Crear(new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 1));
        Assert.Equal(new DateOnly(2026, 12, 1), invertido.Desde);

        // El último día se incluye completo (hora de Honduras)
        Assert.Equal(new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.FromHours(-6)), invertido.FinUtc);
    }

    [Fact]
    public void Csv_abre_en_excel_con_tildes_y_escapa_comas_comillas_y_formulas()
    {
        var bytes = Csv.Generar(new[]
        {
            new object?[] { "Código", "Salón" },
            new object?[] { "Reunión, anual", "Dijo \"hola\"" },
            new object?[] { "=HYPERLINK(\"x\")", -5 }
        });

        Assert.Equal(Encoding.UTF8.GetPreamble(), bytes.Take(3));
        var texto = Encoding.UTF8.GetString(bytes.Skip(3).ToArray());
        var lineas = texto.Split("\r\n");

        Assert.Equal("Código,Salón", lineas[0]);
        Assert.Equal("\"Reunión, anual\",\"Dijo \"\"hola\"\"\"", lineas[1]);
        Assert.Equal("\"'=HYPERLINK(\"\"x\"\")\",-5", lineas[2]);  // fórmula neutralizada; número negativo intacto
    }
}
