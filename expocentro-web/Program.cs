using System.Globalization;
using Expocentro.Web.Data;
using Expocentro.Web.Seguridad;
using Expocentro.Web.Services;
using Expocentro.Web.Services.Notificaciones;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Web;

var builder = WebApplication.CreateBuilder(args);

// No revelar el servidor en la cabecera "Server" (en Azure/IIS lo quita web.config)
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

// ============================
// REGISTROS (LOGS)
// ============================
// En Azure App Service escribe en los registros de la app (Log stream y
// archivos en LogFiles/Application) cuando "Registro de aplicaciones" está
// activado en el portal. Fuera de Azure no hace nada. Ver docs/operacion.md.
builder.Logging.AddAzureWebAppDiagnostics();

// ============================
// BASE DE DATOS Y SERVICIOS
// ============================

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<UsuarioSincronizacionService>();
builder.Services.AddScoped<DisponibilidadService>();
builder.Services.AddScoped<SolicitudEstadoService>();
builder.Services.AddScoped<AuditoriaService>();
builder.Services.AddScoped<Expocentro.Web.Services.Tickets.TicketService>();
builder.Services.AddScoped<Expocentro.Web.Services.Reportes.ReportesService>();
// Manual de usuario (/ayuda): docs/manual.md se copia a la salida como Ayuda/manual.md
builder.Services.AddSingleton(_ => Expocentro.Web.Services.Ayuda.ManualUsuario.Cargar(
    Path.Combine(AppContext.BaseDirectory, "Ayuda", "manual.md")));

// Cuentas de demostración (apagadas salvo Demo:Habilitado=true y sus contraseñas)
builder.Services.Configure<CuentasDemoOptions>(builder.Configuration.GetSection("Demo"));
builder.Services.AddSingleton<CuentasDemo>();

// Máximo 10 intentos de inicio de sesión demo cada 5 minutos por IP
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(CuentasDemo.PoliticaIntentos, context =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(5)
            }));
});

// Chequeo de salud en /api/salud (disponibilidad y base de datos).
// Tiempo máximo de 10 s: la primera conexión a PostgreSQL tras un arranque en frío
// (F1) tarda unos 4 s; con 10 s hay margen sin dejar al monitoreo esperando de más.
builder.Services.AddHealthChecks()
    .AddCheck<SaludBaseDatos>("base-de-datos", timeout: TimeSpan.FromSeconds(10));

// ============================
// NOTIFICACIONES POR CORREO
// ============================
// Con Notificaciones:Habilitado=true, Remitente y AzureAd:ClientSecret se envía
// por Microsoft Graph; si no, los correos solo se registran en el log.

builder.Services.Configure<NotificacionesOptions>(
    builder.Configuration.GetSection("Notificaciones"));

builder.Services.AddHttpClient("graph");
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<ColaCorreos>();
builder.Services.AddHostedService<CorreoBackgroundService>();
builder.Services.AddScoped<NotificacionService>();
builder.Services.AddScoped<TicketNotificacionService>();

var notificaciones = builder.Configuration
    .GetSection("Notificaciones").Get<NotificacionesOptions>() ?? new();

var graphConfigurado =
    notificaciones.Habilitado
    && !string.IsNullOrWhiteSpace(notificaciones.Remitente)
    && !string.IsNullOrWhiteSpace(builder.Configuration["AzureAd:ClientSecret"]);

if (graphConfigurado)
    builder.Services.AddSingleton<ICorreoEmisor, GraphCorreoEmisor>();
else
    builder.Services.AddSingleton<ICorreoEmisor, LogCorreoEmisor>();

// ============================
// AUTENTICACIÓN
// ============================
// - Si existe la sección AzureAd:ClientId => Microsoft Entra ID.
// - Si no, en Development (o con Autenticacion:PermitirAccesoDesarrollo=true)
//   se habilita un acceso de prueba para elegir un usuario demo.

var entraConfigurado =
    !string.IsNullOrWhiteSpace(builder.Configuration["AzureAd:ClientId"]);

var permitirDesarrollo =
    builder.Environment.IsDevelopment()
    || builder.Configuration.GetValue<bool>("Autenticacion:PermitirAccesoDesarrollo");

if (entraConfigurado)
{
    // La sesión se lee de la cookie y Microsoft solo se usa para iniciarla (challenge).
    // Así la cookie también vale para las cuentas de demostración, que no pasan por Microsoft.
    builder.Services
        .AddAuthentication(options =>
        {
            options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
        })
        .AddMicrosoftIdentityWebApp(builder.Configuration.GetSection("AzureAd"));

    // Al validar el token: registrar/actualizar el usuario y agregar roles
    builder.Services.Configure<OpenIdConnectOptions>(
        OpenIdConnectDefaults.AuthenticationScheme,
        options =>
        {
            var anterior = options.Events.OnTokenValidated;

            options.Events.OnTokenValidated = async context =>
            {
                await anterior(context);

                var servicio = context.HttpContext.RequestServices
                    .GetRequiredService<UsuarioSincronizacionService>();

                var identidad = await servicio
                    .SincronizarEntraAsync(context.Principal!);

                if (identidad == null)
                {
                    context.Fail("El usuario está desactivado en Expocentro.");
                    return;
                }

                context.Principal!.AddIdentity(identidad);
            };

            // Errores al volver de Microsoft (usuario desactivado, consentimiento
            // cancelado, secreto vencido...): mostrar una pantalla amigable.
            options.Events.OnRemoteFailure = context =>
            {
                var logger = context.HttpContext.RequestServices
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger("Expocentro.EntraId");

                logger.LogWarning(context.Failure,
                    "Falló el inicio de sesión con Entra ID");

                var desactivado = context.Failure?.Message
                    .Contains("desactivado", StringComparison.OrdinalIgnoreCase) == true;

                context.Response.Redirect(
                    "/Cuenta/ErrorInicio" + (desactivado ? "?motivo=desactivado" : ""));
                context.HandleResponse();
                return Task.CompletedTask;
            };
        });

    builder.Services.Configure<CookieAuthenticationOptions>(
        CookieAuthenticationDefaults.AuthenticationScheme,
        options => options.AccessDeniedPath = "/Cuenta/AccesoDenegado");

    builder.Services.AddSingleton(new ModoAutenticacion(TipoAutenticacion.EntraId));
}
else if (permitirDesarrollo)
{
    builder.Services
        .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
        .AddCookie(options =>
        {
            options.LoginPath = "/Cuenta/AccesoDesarrollo";
            options.AccessDeniedPath = "/Cuenta/AccesoDenegado";
            options.Cookie.Name = "Expocentro.Dev";
        });

    builder.Services.AddSingleton(new ModoAutenticacion(TipoAutenticacion.Desarrollo));
}
else
{
    throw new InvalidOperationException(
        "Configure la sección 'AzureAd' (TenantId, ClientId, ClientSecret) " +
        "o habilite 'Autenticacion:PermitirAccesoDesarrollo' solo en ambientes de prueba.");
}

// ============================
// AUTORIZACIÓN
// ============================

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(Politicas.Coordinacion, p =>
        p.RequireRole(Roles.Coordinador, Roles.Administrador));

    options.AddPolicy(Politicas.Administracion, p =>
        p.RequireRole(Roles.Administrador));
});

// Todas las páginas requieren inicio de sesión salvo [AllowAnonymous]
builder.Services.AddControllersWithViews(options =>
{
    var politica = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    options.Filters.Add(new AuthorizeFilter(politica));
});

// ============================
// APLICACIÓN
// ============================

var app = builder.Build();

if (notificaciones.Habilitado && !graphConfigurado)
{
    app.Logger.LogWarning(
        "Notificaciones:Habilitado=true pero falta Notificaciones:Remitente o AzureAd:ClientSecret. " +
        "Los correos solo se registrarán en el log.");
}

var cultura = new CultureInfo("es-HN");

app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(cultura),
    SupportedCultures = new[] { cultura },
    SupportedUICultures = new[] { cultura }
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// 404 y otros errores sin contenido: página propia con el diseño de la app
app.UseStatusCodePagesWithReExecute("/estado/{0}");

app.UseHttpsRedirection();
app.UseCabecerasSeguridad(app.Environment);
app.UseRouting();
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Disponibilidad: 200 {"ok":true,...} si la app y PostgreSQL responden; 503 {"ok":false,...} si no.
// Público, sin sesión y sin caché (no-store). /salud queda como alias.
var opcionesSalud = new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    ResponseWriter = SaludRespuesta.EscribirAsync
};
app.MapHealthChecks("/api/salud", opcionesSalud);
app.MapHealthChecks("/salud", opcionesSalud);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
