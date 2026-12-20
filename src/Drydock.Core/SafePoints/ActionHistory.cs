namespace Drydock.Core.SafePoints;

/// <summary>Qué hizo Drydock.</summary>
public enum HistoryAction
{
    Uninstall,
    Update,

    /// <summary>Deshizo una desinstalación o una actualización anterior.</summary>
    Undo,
}

/// <summary>Cómo terminó.</summary>
public enum HistoryOutcome
{
    Completed,
    RebootRequired,
    Cancelled,
    Failed,
}

/// <summary>Una línea del historial de acciones.</summary>
/// <param name="FromVersion">La versión que había antes.</param>
/// <param name="ToVersion">La versión que quedó (al actualizar o al deshacer).</param>
/// <param name="SafePoint">El punto seguro que se guardó antes; <c>null</c> si no se pudo o ya caducó.</param>
/// <param name="Undone">Ya se ha deshecho: no se puede deshacer otra vez.</param>
public sealed record HistoryEntry(
    Guid Id,
    DateTimeOffset At,
    HistoryAction Action,
    string AppName,
    string? FromVersion,
    string? ToVersion,
    HistoryOutcome Outcome,
    SafePoint? SafePoint = null,
    bool Undone = false);

/// <summary>Dónde se guarda el historial (con los puntos seguros dentro).</summary>
public interface IActionHistoryStore
{
    Task<IReadOnlyList<HistoryEntry>> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(IReadOnlyList<HistoryEntry> entries, CancellationToken cancellationToken = default);
}
