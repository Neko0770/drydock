using Drydock.Core.SelfUpdate;
using Velopack;
using Velopack.Sources;

namespace Drydock.Windows.SelfUpdate;

/// <summary>
/// Actualiza Drydock con Velopack desde las releases de GitHub (el instalador y la versión portable las
/// crea el workflow <c>release.yml</c>). Las reglas (cuándo instalar, qué es obligatorio) están en Core.
/// </summary>
public sealed class VelopackSelfUpdater : ISelfUpdater
{
    /// <summary>De dónde salen las versiones nuevas.</summary>
    public const string RepositoryUrl = "https://github.com/Neko0770/drydock";

    private readonly UpdateManager? _manager = TryCreate();
    private UpdateInfo? _latest;

    public bool IsInstalled => _manager?.IsInstalled == true;

    public string? CurrentVersion => IsInstalled ? _manager!.CurrentVersion?.ToString() : null;

    public async Task<SelfUpdateInfo?> CheckAsync(CancellationToken cancellationToken = default)
    {
        if (!IsInstalled)
        {
            return null;
        }

        _latest = await _manager!.CheckForUpdatesAsync().WaitAsync(cancellationToken);
        if (_latest?.TargetFullRelease is not { } release)
        {
            return null;
        }

        var notes = release.NotesMarkdown;
        return new SelfUpdateInfo(release.Version.ToString(), notes, SelfUpdateRules.IsMandatory(notes));
    }

    public Task DownloadAsync(IProgress<int>? progress = null, CancellationToken cancellationToken = default)
    {
        var latest = _latest ?? throw new InvalidOperationException("Primero hay que buscar la versión nueva.");
        return Manager().DownloadUpdatesAsync(latest, percent => progress?.Report(percent), cancellationToken);
    }

    public void ApplyAndRestart() => Manager().ApplyUpdatesAndRestart(Pending());

    public void ApplyOnExit() => Manager().WaitExitThenApplyUpdates(Pending(), silent: true, restart: false);

    // Ejecutado desde Rider (sin instalar) Velopack no tiene dónde buscar: entonces no hay actualizaciones
    private static UpdateManager? TryCreate()
    {
        try
        {
            return new UpdateManager(new GithubSource(RepositoryUrl, null, false));
        }
        catch (Exception exception) when (exception is InvalidOperationException or IOException or NotSupportedException)
        {
            return null;
        }
    }

    private UpdateManager Manager() => _manager ?? throw new InvalidOperationException("Drydock no está instalado.");

    private VelopackAsset Pending() =>
        _latest?.TargetFullRelease ?? throw new InvalidOperationException("No hay ninguna versión nueva descargada.");
}
