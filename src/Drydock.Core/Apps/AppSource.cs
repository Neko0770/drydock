namespace Drydock.Core.Apps;

/// <summary>De dónde ha salido la información de una app.</summary>
public enum AppSource
{
    /// <summary>Claves <c>Uninstall</c> del registro de Windows (programas clásicos).</summary>
    Registry,

    /// <summary>Paquetes MSIX, como las apps de la Microsoft Store.</summary>
    Msix,
}
