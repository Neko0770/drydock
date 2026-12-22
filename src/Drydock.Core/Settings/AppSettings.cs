namespace Drydock.Core.Settings;

/// <summary>Las preferencias del usuario que se guardan entre sesiones.</summary>
public sealed record AppSettings
{
    /// <summary>Idioma elegido (<c>en</c>, <c>es</c>, <c>ca</c>); <c>null</c> = el del sistema.</summary>
    public string? Language { get; init; }

    /// <summary>
    /// Al cerrar la ventana, Drydock sigue en la bandeja del sistema buscando actualizaciones y avisa con notificaciones.
    /// Por defecto no: solo busca mientras está abierto (decisión de Angel).
    /// </summary>
    public bool RunInBackground { get; init; }

    /// <summary>Cada cuántas horas se buscan actualizaciones (además de al arrancar). Entre 1 y 168.</summary>
    public int UpdateCheckIntervalHours { get; init; } = 6;

    /// <summary>Días que se guarda la cuarentena antes de borrarse para siempre; <c>null</c> = siempre. 7 por defecto (decisión de Angel).</summary>
    public int? QuarantineRetentionDays { get; init; } = 7;

    /// <summary>Modo simulación: Drydock enseña qué quitaría, pero no toca nada.</summary>
    public bool SimulationMode { get; init; }

    /// <summary>Pedir a Windows un punto de restauración antes de los lotes (desinstalar varias y «Actualizar todo»). Sí por defecto (decisión de Angel).</summary>
    public bool CreateRestorePointBeforeBatches { get; init; } = true;

    /// <summary>Último uso preciso: lee también Prefetch, que pide un UAC una vez por sesión. No por defecto (decisión de Angel: lo elige el usuario).</summary>
    public bool PreciseLastUse { get; init; }

    /// <summary>Tema de la ventana. Por defecto, el de Windows (decisión de Angel).</summary>
    public AppTheme Theme { get; init; } = AppTheme.System;

    /// <summary>Ver las apps en lista en vez de en tarjetas (las tarjetas son lo predeterminado, decisión de Angel).</summary>
    public bool UseListView { get; init; }

    /// <summary>El panel de acciones de la izquierda está plegado.</summary>
    public bool SidePanelCollapsed { get; init; }

    /// <summary>
    /// Drydock se actualiza solo (se descarga en segundo plano y se instala al cerrar). Si no, avisa y el usuario elige.
    /// Las actualizaciones obligatorias se instalan siempre (decisión de Angel, F6). No por defecto.
    /// </summary>
    public bool AutoUpdateDrydock { get; init; }

    /// <summary>Ya se enseñó el tutorial (sale solo la primera vez; se puede volver a ver en Ajustes).</summary>
    public bool TutorialSeen { get; init; }

    /// <summary>La versión de Drydock de la última vez que se abrió: si ahora es más nueva, salen las «Novedades».</summary>
    public string? LastSeenVersion { get; init; }
}

/// <summary>Tema de la ventana: el de Windows, claro (con los colores del pato) u oscuro.</summary>
public enum AppTheme
{
    System,
    Light,
    Dark,
}
