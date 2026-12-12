using Expocentro.Web.Models;
using Expocentro.Web.Services.Tickets;

namespace Expocentro.Web.Services.Reportes;

// =================================================
// Datos de entrada (una fila por solicitud o ticket del período)
// =================================================

/// <summary>Solicitud de evento con las fechas clave tomadas de su historial.</summary>
public record FilaSolicitudReporte(
    int Id,
    string Codigo,
    string Evento,
    TipoEvento Tipo,
    string Estado,
    string Departamento,
    string Salon,
    DateTime Inicio,
    DateTime Fin,
    int Personas,
    DateTimeOffset Creada,
    DateTimeOffset? Enviada,
    DateTimeOffset? EnRevision,
    DateTimeOffset? Decision,
    string? EstadoDecision)
{
    public bool FueEnviada => Enviada != null || Decision != null;
    public bool FueRevisada => EnRevision != null || Decision != null;
    public bool FueAprobada => EstadoDecision == Estados.Aprobada;
    public bool FueRechazada => EstadoDecision == Estados.Rechazada;

    /// <summary>Horas entre el envío y la decisión de Coordinación.</summary>
    public double? HorasRespuesta =>
        Enviada != null && Decision != null ? (Decision.Value - Enviada.Value).TotalHours : null;
}

/// <summary>Ticket con sus fechas de atención.</summary>
public record FilaTicketReporte(
    int Id,
    string Codigo,
    string Area,
    string Categoria,
    string Prioridad,
    string Estado,
    string Departamento,
    string? Asignado,
    DateTimeOffset Creado,
    DateTimeOffset Limite,
    DateTimeOffset? Resolucion,
    DateTimeOffset? Cierre)
{
    public bool FueAtendido => Asignado != null || Resolucion != null || Estado == TicketEstados.Cerrado;
    public bool FueResuelto => Resolucion != null || Estado == TicketEstados.Cerrado;
    public bool FueCerrado => Estado == TicketEstados.Cerrado;
    public bool Cancelado => Estado == TicketEstados.Cancelado;
    public bool ATiempo => Resolucion != null && Resolucion <= Limite;

    public double? HorasResolucion => Resolucion != null ? (Resolucion.Value - Creado).TotalHours : null;

    public bool VencidoAbierto(DateTimeOffset ahora) =>
        TicketEstados.Abiertos.Contains(Estado) && Limite < ahora;
}

// =================================================
// Resultados
// =================================================

/// <summary>Etapa del embudo: cantidad y conversión respecto al inicio y a la etapa anterior.</summary>
public record EtapaEmbudo(string Nombre, string Descripcion, int Cantidad, double? PorcentajeInicio, double? PorcentajeAnterior);

public record ResumenEventos(
    IReadOnlyList<EtapaEmbudo> Embudo,
    double? TasaAprobacion,
    int Aprobadas,
    int Rechazadas,
    int Canceladas,
    int Borradores,
    double? HorasRespuestaPromedio,
    int PersonasAprobadas,
    int ExternosRegistrados,
    IReadOnlyList<(string Salon, int Eventos, int Personas)> PorSalon);

public record ResumenArea(string Area, int Creados, int Resueltos, double? PorcentajeATiempo, double? HorasPromedio);

public record ResumenTickets(
    IReadOnlyList<EtapaEmbudo> Embudo,
    double? PorcentajeATiempo,
    int Resueltos,
    int ResueltosATiempo,
    int Cancelados,
    int AbiertosVencidos,
    double? HorasResolucionPromedio,
    IReadOnlyList<ResumenArea> PorArea);

/// <summary>
/// Cálculo de la métrica clave y del embudo. Funciones puras (sin base de datos)
/// para poder probarlas.
/// </summary>
public static class ReporteCalculos
{
    public static double? Porcentaje(int parte, int total) =>
        total == 0 ? null : Math.Round(100.0 * parte / total, 1);

    public static IReadOnlyList<EtapaEmbudo> Embudo(params (string Nombre, string Descripcion, int Cantidad)[] etapas)
    {
        var lista = new List<EtapaEmbudo>();
        for (var i = 0; i < etapas.Length; i++)
        {
            var (nombre, descripcion, cantidad) = etapas[i];
            lista.Add(new EtapaEmbudo(nombre, descripcion, cantidad,
                i == 0 ? null : Porcentaje(cantidad, etapas[0].Cantidad),
                i == 0 ? null : Porcentaje(cantidad, etapas[i - 1].Cantidad)));
        }
        return lista;
    }

    private static double? Promedio(IEnumerable<double?> valores)
    {
        var v = valores.Where(x => x.HasValue).Select(x => x!.Value).ToList();
        return v.Count == 0 ? null : Math.Round(v.Average(), 1);
    }

    /// <summary>
    /// Embudo de solicitudes internas (las externas las registra Coordinación ya
    /// confirmadas y no pasan por el embudo). Métrica clave: tasa de aprobación
    /// = aprobadas / (aprobadas + rechazadas).
    /// </summary>
    public static ResumenEventos Eventos(IEnumerable<FilaSolicitudReporte> filas)
    {
        var todas = filas.ToList();
        var internas = todas.Where(x => x.Tipo == TipoEvento.Interno).ToList();
        var aprobadas = internas.Count(x => x.FueAprobada);
        var rechazadas = internas.Count(x => x.FueRechazada);

        var embudo = Embudo(
            ("Creadas", "Solicitudes iniciadas por los empleados", internas.Count),
            ("Enviadas", "Llegaron a Coordinación", internas.Count(x => x.FueEnviada)),
            ("Revisadas", "Coordinación las tomó o ya decidió", internas.Count(x => x.FueRevisada)),
            ("Aprobadas", "El evento quedó confirmado", aprobadas));

        // Ocupación: eventos internos y externos que siguen confirmados (no los cancelados después)
        var aprobadasTodas = todas.Where(x => x.Estado == Estados.Aprobada).ToList();

        return new ResumenEventos(
            embudo,
            Porcentaje(aprobadas, aprobadas + rechazadas),
            aprobadas,
            rechazadas,
            internas.Count(x => x.Estado == Estados.Cancelada),
            internas.Count(x => x.Estado == Estados.Borrador),
            Promedio(internas.Select(x => x.HorasRespuesta)),
            aprobadasTodas.Sum(x => x.Personas),
            todas.Count(x => x.Tipo == TipoEvento.Externo),
            aprobadasTodas
                .GroupBy(x => x.Salon)
                .Select(g => (g.Key, g.Count(), g.Sum(x => x.Personas)))
                .OrderByDescending(x => x.Item2).ThenBy(x => x.Key)
                .ToList());
    }

    /// <summary>
    /// Embudo de tickets. Métrica clave: porcentaje de tickets resueltos dentro
    /// de la fecha límite de su prioridad.
    /// </summary>
    public static ResumenTickets Tickets(IEnumerable<FilaTicketReporte> filas, DateTimeOffset ahora)
    {
        var t = filas.ToList();
        var conResolucion = t.Where(x => x.Resolucion != null).ToList();
        var aTiempo = conResolucion.Count(x => x.ATiempo);

        var embudo = Embudo(
            ("Creados", "Tickets recibidos por las áreas", t.Count),
            ("Atendidos", "Un agente lo tomó o fue asignado", t.Count(x => x.FueAtendido)),
            ("Resueltos", "El área marcó la solución", t.Count(x => x.FueResuelto)),
            ("Cerrados", "Confirmados por el solicitante o cerrados por el área", t.Count(x => x.FueCerrado)));

        return new ResumenTickets(
            embudo,
            Porcentaje(aTiempo, conResolucion.Count),
            conResolucion.Count,
            aTiempo,
            t.Count(x => x.Cancelado),
            t.Count(x => x.VencidoAbierto(ahora)),
            Promedio(t.Select(x => x.HorasResolucion)),
            t.GroupBy(x => x.Area)
                .Select(g =>
                {
                    var res = g.Where(x => x.Resolucion != null).ToList();
                    return new ResumenArea(g.Key, g.Count(), g.Count(x => x.FueResuelto),
                        Porcentaje(res.Count(x => x.ATiempo), res.Count),
                        Promedio(g.Select(x => x.HorasResolucion)));
                })
                .OrderBy(x => x.Area)
                .ToList());
    }
}
