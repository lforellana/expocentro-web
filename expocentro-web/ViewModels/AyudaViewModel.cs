using Expocentro.Web.Services.Ayuda;

namespace Expocentro.Web.ViewModels;

public class AyudaViewModel
{
    public required string Introduccion { get; init; }

    /// <summary>Secciones que se muestran (las del rol, o todas con ?todo=true).</summary>
    public required IReadOnlyList<SeccionManual> Secciones { get; init; }

    /// <summary>Cuántas secciones quedaron fuera por el rol.</summary>
    public int Ocultas { get; init; }

    public bool Todo { get; init; }

    /// <summary>Texto para «Te mostramos las secciones para…».</summary>
    public required string Perfil { get; init; }
}
