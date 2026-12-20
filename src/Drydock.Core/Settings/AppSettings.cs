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
}
