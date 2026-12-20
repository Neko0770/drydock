namespace Drydock.Core.Apps;

/// <summary>Para qué procesador está compilada la app, si se sabe.</summary>
public enum AppArchitecture
{
    Unknown,
    X86,
    X64,
    Arm64,

    /// <summary>Funciona en cualquier procesador (habitual en paquetes MSIX).</summary>
    Neutral,
}
