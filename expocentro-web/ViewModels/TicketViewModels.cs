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
    string Solicitante,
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

    // ---------- Gestión (agentes) ----------

    /// <summary>Responsable del área o Administrador: asigna a cualquier agente.</summary>
    public bool EsResponsable { get; set; }

    /// <summary>Agentes activos del área, para asignar.</summary>
    public List<SelectListItem> Agentes { get; set; } = new();

    /// <summary>Estados a los que el agente puede pasar el ticket.</summary>
    public IReadOnlyList<string> EstadosSiguientes { get; set; } = Array.Empty<string>();

    public List<PrioridadTicket> Prioridades { get; set; } = new();

    /// <summary>El solicitante confirma la solución o reabre el ticket.</summary>
    public bool PuedeConfirmar { get; set; }
}

/// <summary>Bandeja de tickets de los agentes de un área.</summary>
public class BandejaTicketsViewModel
{
    public static readonly (string Clave, string Texto)[] Vistas =
    {
        ("sin-asignar", "Sin asignar"),
        ("mios", "Asignados a mí"),
        ("abiertos", "Abiertos"),
        ("vencidos", "Fuera de tiempo"),
        ("resueltos", "Resueltos"),
        ("cerrados", "Cerrados")
    };

    public string Vista { get; set; } = "sin-asignar";

    public int? AreaId { get; set; }

    public string? Texto { get; set; }

    public List<AreaServicio> Areas { get; set; } = new();

    public Dictionary<string, int> Conteos { get; set; } = new();

    public List<TicketFila> Tickets { get; set; } = new();
}

/// <summary>Administración de un área de servicio y sus agentes.</summary>
public class AreaServicioEditViewModel
{
    public int Id { get; set; }

    [Display(Name = "Nombre")]
    [Required(ErrorMessage = "Escriba el nombre del área.")]
    [StringLength(100)]
    public string Nombre { get; set; } = string.Empty;

    public string Prefijo { get; set; } = string.Empty;

    [Display(Name = "Descripción")]
    [StringLength(300)]
    public string? Descripcion { get; set; }

    [Display(Name = "Buzón de notificaciones")]
    [EmailAddress(ErrorMessage = "Escriba un correo válido.")]
    [StringLength(150)]
    public string? CorreoNotificacion { get; set; }

    [Display(Name = "Área activa (recibe tickets nuevos)")]
    public bool Activo { get; set; }

    public List<AgenteArea> Agentes { get; set; } = new();

    /// <summary>Usuarios activos que todavía no son agentes del área.</summary>
    public List<SelectListItem> Candidatos { get; set; } = new();
}
