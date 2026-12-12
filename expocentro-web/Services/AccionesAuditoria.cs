namespace Expocentro.Web.Services;

/// <summary>
/// Códigos de acción de la bitácora de auditoría ("Categoria.Accion")
/// y sus nombres para mostrar.
/// </summary>
public static class AccionesAuditoria
{
    public const string SesionInicio = "Sesion.Inicio";
    public const string SesionCierre = "Sesion.Cierre";
    public const string SesionRechazada = "Sesion.Rechazada";
    public const string AccesoDenegado = "Sesion.AccesoDenegado";

    public const string UsuarioRegistro = "Usuario.Registro";
    public const string UsuarioRolEntra = "Usuario.RolEntra";
    public const string UsuarioEditar = "Usuario.Editar";

    public const string SolicitudCrear = "Solicitud.Crear";
    public const string SolicitudEditar = "Solicitud.Editar";
    public const string SolicitudEnviar = "Solicitud.Enviar";
    public const string SolicitudCancelar = "Solicitud.Cancelar";

    public const string CoordinacionRevisar = "Coordinacion.Revisar";
    public const string CoordinacionAprobar = "Coordinacion.Aprobar";
    public const string CoordinacionRechazar = "Coordinacion.Rechazar";
    public const string CoordinacionCancelar = "Coordinacion.Cancelar";

    public const string EventoExternoCrear = "EventoExterno.Crear";
    public const string EventoExternoEditar = "EventoExterno.Editar";

    public const string AdjuntoSubir = "Adjunto.Subir";
    public const string AdjuntoEliminar = "Adjunto.Eliminar";

    public const string TicketCrear = "Ticket.Crear";
    public const string TicketComentar = "Ticket.Comentar";
    public const string TicketCancelar = "Ticket.Cancelar";
    public const string TicketAdjuntoSubir = "Ticket.AdjuntoSubir";
    public const string TicketAdjuntoEliminar = "Ticket.AdjuntoEliminar";
    public const string TicketAsignar = "Ticket.Asignar";
    public const string TicketEstado = "Ticket.Estado";
    public const string TicketPrioridad = "Ticket.Prioridad";

    public const string AreaEditar = "Area.Editar";
    public const string AreaAgente = "Area.Agente";

    public const string SalonCrear = "Salon.Crear";
    public const string SalonEditar = "Salon.Editar";

    public const string ReporteExportar = "Reporte.Exportar";

    public static readonly IReadOnlyDictionary<string, string> Nombres =
        new Dictionary<string, string>
        {
            [SesionInicio] = "Inicio de sesión",
            [SesionCierre] = "Cierre de sesión",
            [SesionRechazada] = "Inicio rechazado (usuario inactivo)",
            [AccesoDenegado] = "Acceso denegado",
            [UsuarioRegistro] = "Usuario registrado",
            [UsuarioRolEntra] = "Rol actualizado desde Entra ID",
            [UsuarioEditar] = "Usuario modificado",
            [SolicitudCrear] = "Solicitud creada",
            [SolicitudEditar] = "Solicitud modificada",
            [SolicitudEnviar] = "Solicitud enviada",
            [SolicitudCancelar] = "Solicitud cancelada",
            [CoordinacionRevisar] = "Tomada para revisión",
            [CoordinacionAprobar] = "Solicitud aprobada",
            [CoordinacionRechazar] = "Solicitud rechazada",
            [CoordinacionCancelar] = "Cancelada por Coordinación",
            [EventoExternoCrear] = "Evento externo registrado",
            [EventoExternoEditar] = "Evento externo modificado",
            [AdjuntoSubir] = "Archivo adjuntado",
            [AdjuntoEliminar] = "Archivo eliminado",
            [TicketCrear] = "Ticket creado",
            [TicketComentar] = "Comentario en ticket",
            [TicketCancelar] = "Ticket cancelado",
            [TicketAdjuntoSubir] = "Archivo adjuntado a ticket",
            [TicketAdjuntoEliminar] = "Archivo eliminado de ticket",
            [TicketAsignar] = "Ticket asignado",
            [TicketEstado] = "Cambio de estado de ticket",
            [TicketPrioridad] = "Cambio de prioridad de ticket",
            [AreaEditar] = "Área de servicio modificada",
            [AreaAgente] = "Agentes de área modificados",
            [SalonCrear] = "Salón creado",
            [SalonEditar] = "Salón modificado",
            [ReporteExportar] = "Reporte exportado"
        };

    /// <summary>Categorías para el filtro de la pantalla (prefijo → nombre).</summary>
    public static readonly IReadOnlyDictionary<string, string> Categorias =
        new Dictionary<string, string>
        {
            ["Sesion"] = "Sesiones y accesos",
            ["Solicitud"] = "Solicitudes",
            ["Coordinacion"] = "Coordinación",
            ["EventoExterno"] = "Eventos externos",
            ["Adjunto"] = "Archivos adjuntos",
            ["Ticket"] = "Tickets",
            ["Area"] = "Áreas de servicio",
            ["Usuario"] = "Usuarios",
            ["Salon"] = "Salones",
            ["Reporte"] = "Reportes"
        };

    public static string Nombre(string accion) =>
        Nombres.TryGetValue(accion, out var nombre) ? nombre : accion;

    public static string Categoria(string accion) =>
        accion.Split('.')[0];
}
