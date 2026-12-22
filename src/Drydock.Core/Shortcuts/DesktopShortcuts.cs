using Drydock.Core.Apps;
using Drydock.Core.SafePoints;
using Drydock.Core.Updates;

namespace Drydock.Core.Shortcuts;

/// <summary>Un acceso directo del escritorio que apuntaba a una app justo antes de actualizarla.</summary>
/// <param name="SearchRoot">Dónde buscar el ejecutable nuevo si la versión nueva se instala en otra carpeta (la carpeta de encima).</param>
public sealed record ShortcutSnapshot(string LinkPath, string TargetPath, string? Arguments, string BackupPath, string? SearchRoot);

/// <summary>Guarda los accesos directos de una app antes de actualizarla y vuelve a crear los que desaparezcan.</summary>
public interface IDesktopShortcuts
{
    Task<IReadOnlyList<ShortcutSnapshot>> SnapshotAsync(InstalledApp app, CancellationToken cancellationToken = default);

    /// <summary>Vuelve a crear los que ya no están (apuntando a la versión nueva si se ha movido). Devuelve cuántos.</summary>
    Task<int> RestoreMissingAsync(IReadOnlyList<ShortcutSnapshot> snapshots, CancellationToken cancellationToken = default);
}

/// <summary>
/// Envuelve el actualizador: algunos instaladores (Blender, por ejemplo) quitan el acceso directo del escritorio al
/// instalar la versión nueva en otra carpeta. Si pasa, se vuelve a crear (idea de Angel). La posición la decide Windows.
/// </summary>
public sealed class ShortcutKeepingUpdater(IPackageUpdater inner, IDesktopShortcuts shortcuts, SafePointLinks links) : IPackageUpdater
{
    public async Task<UpdateResult> UpdateAsync(UpdateRequest request, IProgress<UpdateProgress>? progress, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var app = links.AppFor(request.PackageId);
        IReadOnlyList<ShortcutSnapshot> before = app is null ? [] : await shortcuts.SnapshotAsync(app, cancellationToken).ConfigureAwait(false);
        var result = await inner.UpdateAsync(request, progress, cancellationToken).ConfigureAwait(false);
        if (before.Count > 0 && result.Outcome is UpdateOutcome.Completed or UpdateOutcome.RebootRequired)
        {
            await shortcuts.RestoreMissingAsync(before, CancellationToken.None).ConfigureAwait(false);
        }

        return result;
    }
}
