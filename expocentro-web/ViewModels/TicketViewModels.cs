using System.ComponentModel.DataAnnotations;
using Expocentro.Web.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Expocentro.Web.ViewModels;

/// <summary>Formulario "Nuevo ticket" para un área.</summary>
public class TicketCreateViewModel
{
    public int AreaServicioId { get; set; }

    [Display(Name = "Categoría")]
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione una categoría.")]
    public int CategoriaTicketId { get; set; }

    [Display(Name = "Prioridad")]
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione la prioridad.")]
    public int PrioridadTicketId { get; set; } = 2; // Media

    [Display(Name = "Asunto")]
    [Required(ErrorMessage = "Escriba un asunto.")]
    [StringLength(150, MinimumLength = 5, ErrorMessage = "El asunto debe tener entre 5 y 150 caracteres.")]
    public string Titulo { get; set; } = string.Empty;

    [Display(Name = "Descripción")]
    [Required(ErrorMessage = "Describa lo que necesita.")]
    [StringLength(4000, MinimumLength = 10, ErrorMessage = "La descripción debe tener entre 10 y 4000 caracteres.")]
    public string Descripcion { get; set; } = string.Empty;

    [Display(Name = "Evento relacionado (opcional)")]
    public int? SolicitudEventoId { get; set; }

    [Display(Name = "Archivo adjunto (opcional)")]
    public IFormFile? Archivo { get; set; }

    // Para mostrar el formulario
    public AreaServicio? Area { get; set; }

    public List<SelectListItem> Categorias { get; set; } = new();

    public List<PrioridadTicket> Prioridades { get; set; } = new();

    public List<SelectListItem> Eventos { get; set; } = new();
}

/// <summary>Fila de "Mis tickets" y de las bandejas.</summary>
public record TicketFila(
    int Id,
    string Codigo,
    string Titulo,
    string Area,
    string AreaIcono,
    string Categoria,
    string Prioridad,
    string Estado,
    string? Asignado,
    DateTimeOffset FechaCreacion,
    DateTimeOffset FechaLimite);

/// <summary>Pantalla "Mis tickets".</summary>
public class MisTicketsViewModel
{
    public string Vista { get; set; } = "abiertos";

    public List<TicketFila> Tickets { get; set; } = new();

    public List<AreaServicio> Areas { get; set; } = new();

    public Dictionary<string, int> Conteos { get; set; } = new();
}

/// <summary>Detalle de un ticket con su conversación, adjuntos e historial.</summary>
public class TicketDetalleViewModel
{
    public Ticket Ticket { get; set; } = null!;

    public bool EsSolicitante { get; set; }

    /// <summary>Agente del área del ticket o Administrador: ve las notas internas.</summary>
    public bool EsAgente { get; set; }

    public bool PuedeComentar { get; set; }

    public bool PuedeCancelar { get; set; }

    public bool PuedeSubir { get; set; }

    public int UsuarioActualId { get; set; }

    public List<ComentarioTicket> Comentarios { get; set; } = new();

    public List<AdjuntoResumen> Adjuntos { get; set; } = new();

    public bool PuedeEliminar(AdjuntoResumen adjunto) =>
        PuedeSubir && (EsAgente || adjunto.SubidoPorUsuarioId == UsuarioActualId);
}
