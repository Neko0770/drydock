namespace Drydock.Core.Startup;

/// <summary>Dónde está apuntado un programa que arranca con Windows.</summary>
public enum StartupLocation
{
    /// <summary><c>HKCU\...\Run</c>: solo para este usuario.</summary>
    UserRun,

    /// <summary><c>HKLM\...\Run</c>: para todos los usuarios (cambiarlo necesita administrador).</summary>
    MachineRun,

    /// <summary><c>HKLM\...\WOW6432Node\...\Run</c>: programas de 32 bits para todos (necesita administrador).</summary>
    MachineRun32,

    /// <summary>La carpeta Inicio del usuario.</summary>
    UserFolder,

    /// <summary>La carpeta Inicio de todos los usuarios (necesita administrador).</summary>
    CommonFolder,
}

/// <summary>Un programa que arranca con Windows.</summary>
/// <param name="Name">El nombre del valor del registro o del archivo de la carpeta Inicio.</param>
/// <param name="Command">Lo que ejecuta, si se sabe.</param>
public sealed record StartupEntry(StartupLocation Location, string Name, string? Command, bool Enabled);

/// <summary>Activar o desactivar uno. Es lo único que se puede pedir: nunca se borra nada (decisión de Angel).</summary>
public sealed record StartupChange(StartupLocation Location, string Name, bool Enable);

public sealed record StartupChangeResult(bool Succeeded, bool Cancelled = false, string? Error = null);

/// <summary>Lee y cambia lo que arranca con Windows.</summary>
public interface IStartupManager
{
    Task<IReadOnlyList<StartupEntry>> ReadAsync(CancellationToken cancellationToken = default);

    Task<StartupChangeResult> SetEnabledAsync(StartupEntry entry, bool enable, CancellationToken cancellationToken = default);
}
