using System.Text;
using Expocentro.Web.Services;

namespace Expocentro.Web.Tests;

/// <summary>
/// Reglas de validación de archivos adjuntos: tamaño, extensión permitida
/// y que el contenido real coincida con la extensión.
/// </summary>
public class ValidadorArchivosTests
{
    private static readonly byte[] Pdf = Encoding.ASCII.GetBytes("%PDF-1.4\n%prueba\n");
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00 };
    private static readonly byte[] Jpg = { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 };

    private static ValidadorArchivos.Resultado Validar(string nombre, byte[] contenido, long? tamano = null) =>
        ValidadorArchivos.Validar(nombre, tamano ?? contenido.Length, new MemoryStream(contenido));

    [Fact]
    public void Acepta_un_pdf_valido_y_detecta_su_tipo()
    {
        var r = Validar("programa.pdf", Pdf);

        Assert.True(r.EsValido);
        Assert.Equal("application/pdf", r.TipoContenido);
        Assert.Equal("programa.pdf", r.NombreSeguro);
    }

    [Fact]
    public void Acepta_png_y_jpg_validos()
    {
        Assert.Equal("image/png", Validar("plano.PNG", Png).TipoContenido);
        Assert.Equal("image/jpeg", Validar("foto.jpeg", Jpg).TipoContenido);
    }

    [Fact]
    public void Rechaza_un_archivo_mayor_a_5_MB()
    {
        var r = Validar("grande.pdf", Pdf, ValidadorArchivos.TamanoMaximoBytes + 1);

        Assert.False(r.EsValido);
        Assert.Contains("máximo es 5 MB", r.Error);
    }

    [Fact]
    public void Acepta_un_archivo_de_exactamente_5_MB()
    {
        Assert.True(Validar("limite.pdf", Pdf, ValidadorArchivos.TamanoMaximoBytes).EsValido);
    }

    [Fact]
    public void Rechaza_un_archivo_vacio()
    {
        Assert.False(Validar("vacio.pdf", Array.Empty<byte>()).EsValido);
    }

    [Fact]
    public void Rechaza_una_extension_no_permitida()
    {
        var r = Validar("script.exe", Encoding.ASCII.GetBytes("MZ..."));

        Assert.False(r.EsValido);
        Assert.Contains("PDF, JPG o PNG", r.Error);
    }

    [Fact]
    public void Rechaza_un_ejecutable_renombrado_a_pdf()
    {
        var r = Validar("factura.pdf", Encoding.ASCII.GetBytes("MZ\x90\0 ejecutable"));

        Assert.False(r.EsValido);
        Assert.Contains("no corresponde a un PDF", r.Error);
    }

    [Fact]
    public void Rechaza_un_png_con_extension_jpg()
    {
        Assert.False(Validar("foto.jpg", Png).EsValido);
    }

    [Fact]
    public void Quita_la_ruta_y_caracteres_peligrosos_del_nombre()
    {
        Assert.Equal("secreto.pdf", ValidadorArchivos.Sanear("../../etc/secreto.pdf"));
        Assert.Equal("secreto.pdf", ValidadorArchivos.Sanear(@"C:\Windows\secreto.pdf"));
        Assert.Equal("a_script_.pdf", ValidadorArchivos.Sanear("a<script>.pdf"));
    }

    [Fact]
    public void Recorta_nombres_largos_conservando_la_extension()
    {
        var nombre = ValidadorArchivos.Sanear(new string('x', 300) + ".pdf");

        Assert.Equal(150, nombre.Length);
        Assert.EndsWith(".pdf", nombre);
    }
}
