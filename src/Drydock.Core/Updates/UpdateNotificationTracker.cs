namespace Drydock.Core.Updates;

/// <summary>
/// Recuerda de qué actualizaciones ya se ha avisado, para no repetir el aviso en cada búsqueda:
/// solo se avisa de un paquete otra vez si sale una versión distinta.
/// </summary>
public sealed class UpdateNotificationTracker
{
    private readonly HashSet<string> _notified = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Devuelve las actualizaciones de las que aún no se ha avisado y las marca como avisadas.</summary>
    public IReadOnlyList<PackageUpdate> TakeNew(IReadOnlyList<PackageUpdate> updates)
    {
        ArgumentNullException.ThrowIfNull(updates);
        return updates.Where(update => _notified.Add($"{update.PackageId}|{update.AvailableVersion}")).ToList();
    }
}
