namespace Drydock.Core.Updates;

/// <summary>Cómo ha ido la lectura de WinGet.</summary>
public enum WinGetReadStatus
{
    /// <summary>Se ha leído bien.</summary>
    Ok,

    /// <summary>WinGet (App Installer) no está instalado en este PC.</summary>
    NotInstalled,

    /// <summary>WinGet está, pero algo ha fallado (sin red, catálogo roto…).</summary>
    Failed,
}

/// <summary>Resultado de leer los paquetes instalados con WinGet.</summary>
public sealed record WinGetReadResult(WinGetReadStatus Status, IReadOnlyList<WinGetPackageInfo> Packages, string? ErrorMessage = null)
{
    public static WinGetReadResult NotInstalled() => new(WinGetReadStatus.NotInstalled, []);

    public static WinGetReadResult Failed(string message) => new(WinGetReadStatus.Failed, [], message);
}
