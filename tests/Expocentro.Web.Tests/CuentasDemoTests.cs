using Expocentro.Web.Seguridad;
using Expocentro.Web.Services.Notificaciones;
using Microsoft.Extensions.Options;

namespace Expocentro.Web.Tests;

/// <summary>
/// Cuentas de demostración: apagadas por defecto, contraseñas solo desde la configuración
/// y sin correos a sus direcciones ficticias.
/// </summary>
public class CuentasDemoTests
{
    private const string Clave = "Clave-de-prueba-123";

    private static CuentasDemo Crear(bool habilitado = true, string? clave = Clave) =>
        new(Options.Create(new CuentasDemoOptions
        {
            Habilitado = habilitado,
            ClaveSolicitante = clave,
            ClaveCoordinador = clave + "-c",
            ClaveAdministrador = clave + "-a"
        }));

    [Fact]
    public void Sin_configuracion_estan_apagadas()
    {
        var demo = new CuentasDemo(Options.Create(new CuentasDemoOptions()));

        Assert.False(demo.Habilitado);
        Assert.Null(demo.Validar("demo.solicitante@expocentro.demo", ""));
    }

    [Fact]
    public void Con_Habilitado_false_no_aceptan_ni_la_clave_correcta()
    {
        var demo = Crear(habilitado: false);

        Assert.False(demo.Habilitado);
        Assert.Null(demo.Validar("demo.solicitante@expocentro.demo", Clave));
    }

    [Fact]
    public void Una_clave_corta_no_activa_la_cuenta()
    {
        var demo = Crear(clave: "corta");

        Assert.Null(demo.Validar("demo.solicitante@expocentro.demo", "corta"));
    }

    [Fact]
    public void Cada_cuenta_entra_con_su_clave_y_su_rol()
    {
        var demo = Crear();

        Assert.True(demo.Habilitado);
        Assert.Equal(Roles.Solicitante, demo.Validar("demo.solicitante@expocentro.demo", Clave)?.Rol);
        Assert.Equal(Roles.Coordinador, demo.Validar(" DEMO.Coordinador@expocentro.demo ", Clave + "-c")?.Rol);
        Assert.Equal(Roles.Administrador, demo.Validar("demo.admin@expocentro.demo", Clave + "-a")?.Rol);
    }

    [Fact]
    public void Rechaza_clave_ajena_incorrecta_o_correo_desconocido()
    {
        var demo = Crear();

        Assert.Null(demo.Validar("demo.admin@expocentro.demo", Clave));            // clave de otra cuenta
        Assert.Null(demo.Validar("demo.solicitante@expocentro.demo", Clave + "x"));
        Assert.Null(demo.Validar("tecnologia@ccichonduras.org", Clave));
    }

    [Fact]
    public void Solo_el_dominio_ficticio_es_demo()
    {
        Assert.True(CuentasDemo.EsDemo("Demo.Admin@Expocentro.Demo"));
        Assert.False(CuentasDemo.EsDemo("usuario@ccichonduras.org"));
        Assert.False(CuentasDemo.EsDemo(null));
    }

    [Fact]
    public async Task No_se_envian_correos_a_las_cuentas_demo()
    {
        var cola = new ColaCorreos();

        cola.Encolar(new CorreoMensaje(new[] { "demo.coordinador@expocentro.demo" }, "Solo demo", "<p></p>"));
        cola.Encolar(new CorreoMensaje(new[] { "demo.admin@expocentro.demo", "persona@ccichonduras.org" }, "Mixto", "<p></p>"));

        // El primero que sale es el mixto: el de solo demo se descartó
        using var tiempo = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        CorreoMensaje? mensaje = null;
        await foreach (var m in cola.LeerTodoAsync(tiempo.Token))
        {
            mensaje = m;
            break;
        }

        Assert.NotNull(mensaje);
        Assert.Equal("Mixto", mensaje.Asunto);
        Assert.Equal(new[] { "persona@ccichonduras.org" }, mensaje.Para);
    }
}
