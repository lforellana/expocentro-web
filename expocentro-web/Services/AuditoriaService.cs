using System.Globalization;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Expocentro.Web.Data;
using Expocentro.Web.Models;
using Expocentro.Web.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace Expocentro.Web.Services;

/// <summary>
/// Agrega registros a la bitácora de auditoría. Los métodos Registrar
/// solo agregan el registro al contexto: se guarda en el mismo
/// SaveChanges que la acción, así ambos quedan o ninguno.
/// </summary>
public partial class AuditoriaService
{
    public const int LargoDescripcion = 500;
    public const int LargoDetalle = 4000;

    // Propiedades que no aportan al detalle de cambios
    private static readonly HashSet<string> Ignorar = new()
    {
        "FechaActualizacion", "FechaCreacion", "EntraObjectId", "Estado", "EstadoId"
    };

    private static readonly Dictionary<string, string> Etiquetas = new()
    {
        ["NombreEvento"] = "Nombre del evento",
        ["FechaHoraInicio"] = "Inicio",
        ["FechaHoraFin"] = "Fin",
        ["CantidadPersonas"] = "Personas",
        ["SalonId"] = "Salón",
        ["SalonPadreId"] = "Salón combinado",
        ["DepartamentoId"] = "Departamento",
        ["DepartamentoCargoId"] = "Departamento a cargo",
        ["CapacidadMaxima"] = "Capacidad",
        ["ReferenciaSap"] = "Referencia SAP",
        ["Descripcion"] = "Descripción"
    };

    private readonly ApplicationDbContext _context;
    private readonly IHttpContextAccessor _http;

    public AuditoriaService(ApplicationDbContext context, IHttpContextAccessor http)
    {
        _context = context;
        _http = http;
    }

    /// <summary>Referencia legible de una solicitud: EV-2026-ABC123 «Nombre».</summary>
    public static string Ref(SolicitudEvento solicitud) =>
        $"{solicitud.Codigo} «{solicitud.NombreEvento}»";

    /// <summary>Registra una acción del usuario autenticado en la petición actual.</summary>
    public void Registrar(
        string accion,
        string descripcion,
        string? entidad = null,
        int? entidadId = null,
        string? detalle = null)
    {
        var usuario = _http.HttpContext?.User;

        Agregar(new RegistroAuditoria
        {
            UsuarioId = LeerUsuarioId(usuario),
            UsuarioNombre = usuario?.Identity?.IsAuthenticated == true
                ? usuario.ObtenerNombre()
                : "Anónimo",
            UsuarioCorreo = LeerCorreo(usuario),
        }, accion, descripcion, entidad, entidadId, detalle);
    }

    /// <summary>
    /// Registra una acción de un usuario que aún no está en la petición
    /// (p. ej. durante el inicio de sesión). Si el usuario es nuevo, EF
    /// completa el UsuarioId al guardar.
    /// </summary>
    public void RegistrarComo(
        Usuario usuario,
        string accion,
        string descripcion,
        string? detalle = null)
    {
        Agregar(new RegistroAuditoria
        {
            Usuario = usuario,
            UsuarioNombre = usuario.Nombre,
            UsuarioCorreo = usuario.Correo
        }, accion, descripcion, "Usuario", usuario.Id == 0 ? null : usuario.Id, detalle);
    }

    /// <summary>
    /// Describe los campos modificados de una entidad rastreada por EF
    /// ("Campo: antes → después"). Llamar antes de SaveChanges.
    /// Devuelve null si no hay cambios.
    /// </summary>
    public async Task<string?> CambiosAsync(object entidad)
    {
        var entrada = _context.Entry(entidad);

        if (entrada.State != EntityState.Modified)
            return null;

        var cambios = new List<string>();

        foreach (var propiedad in entrada.Properties)
        {
            var nombre = propiedad.Metadata.Name;

            if (!propiedad.IsModified || Ignorar.Contains(nombre)
                || Equals(propiedad.OriginalValue, propiedad.CurrentValue))
                continue;

            var antes = await FormatearAsync(nombre, propiedad.OriginalValue);
            var despues = await FormatearAsync(nombre, propiedad.CurrentValue);

            cambios.Add($"{Etiqueta(nombre)}: {antes} → {despues}");
        }

        return cambios.Count == 0 ? null : string.Join("\n", cambios);
    }

    private void Agregar(
        RegistroAuditoria registro,
        string accion,
        string descripcion,
        string? entidad,
        int? entidadId,
        string? detalle)
    {
        registro.Fecha = DateTimeOffset.UtcNow;
        registro.Accion = accion;
        registro.Entidad = entidad;
        registro.EntidadId = entidadId;
        registro.Descripcion = Recortar(descripcion, LargoDescripcion)!;
        registro.Detalle = Recortar(detalle, LargoDetalle);
        registro.DireccionIp = LeerIp();

        _context.RegistrosAuditoria.Add(registro);
    }

    private static int? LeerUsuarioId(ClaimsPrincipal? usuario) =>
        int.TryParse(usuario?.FindFirst(ExpocentroClaims.UsuarioId)?.Value, out var id)
            ? id
            : null;

    private static string? LeerCorreo(ClaimsPrincipal? usuario) =>
        usuario?.FindFirst(ClaimTypes.Email)?.Value
        ?? usuario?.FindFirst("preferred_username")?.Value;

    private string? LeerIp()
    {
        var contexto = _http.HttpContext;

        if (contexto == null)
            return null;

        // En Azure App Service la IP del cliente llega en X-Forwarded-For ("ip:puerto")
        var reenviada = contexto.Request.Headers["X-Forwarded-For"].ToString()
            .Split(',')[0].Trim();

        var ip = string.IsNullOrEmpty(reenviada)
            ? contexto.Connection.RemoteIpAddress?.ToString()
            : QuitarPuerto(reenviada);

        return Recortar(ip, 45);
    }

    private static string QuitarPuerto(string valor)
    {
        // [IPv6]:puerto
        if (valor.StartsWith('['))
        {
            var cierre = valor.IndexOf(']');
            return cierre > 0 ? valor[1..cierre] : valor;
        }

        // IPv4:puerto (una IPv6 sin corchetes tiene varios ':')
        var partes = valor.Split(':');
        return partes.Length == 2 ? partes[0] : valor;
    }

    private async Task<string> FormatearAsync(string propiedad, object? valor)
    {
        if (valor == null)
            return "(vacío)";

        // Llaves foráneas: mostrar el nombre en lugar del número
        if (valor is int id)
        {
            switch (propiedad)
            {
                case "SalonId" or "SalonPadreId":
                    return await _context.Salones.Where(x => x.Id == id)
                        .Select(x => x.Nombre).FirstOrDefaultAsync() ?? $"#{id}";
                case "DepartamentoId" or "DepartamentoCargoId":
                    return await _context.Departamentos.Where(x => x.Id == id)
                        .Select(x => x.Nombre).FirstOrDefaultAsync() ?? $"#{id}";
            }
        }

        return valor switch
        {
            bool b => b ? "Sí" : "No",
            DateTime f => f.ToString("dd/MM/yyyy hh:mm tt", CultureInfo.GetCultureInfo("es-HN")),
            string s when s.Length == 0 => "(vacío)",
            string s => Recortar(s, 120)!,
            _ => Convert.ToString(valor, CultureInfo.InvariantCulture) ?? ""
        };
    }

    private static string Etiqueta(string propiedad)
    {
        if (Etiquetas.TryGetValue(propiedad, out var etiqueta))
            return etiqueta;

        // "ClienteNombre" → "Cliente nombre"
        var separado = PalabrasRegex().Replace(propiedad, " $1").ToLowerInvariant();
        return char.ToUpperInvariant(separado[0]) + separado[1..];
    }

    private static string? Recortar(string? texto, int largo) =>
        texto == null || texto.Length <= largo ? texto : texto[..(largo - 1)] + "…";

    [GeneratedRegex("(?<!^)([A-Z])")]
    private static partial Regex PalabrasRegex();
}
