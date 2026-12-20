namespace Drydock.Core.Apps;

/// <summary>Cómo terminó la desinstalación de una app del lote.</summary>
public sealed record BatchUninstallResult(InstalledApp App, UninstallResult Result);

/// <summary>Por qué app va el lote.</summary>
public sealed record BatchUninstallProgress(int Number, int Total, InstalledApp App);

/// <summary>
/// Desinstala varias apps, una detrás de otra, con su desinstalador oficial.
/// Si una falla o el usuario la cancela, se sigue con las demás; cancelar el lote para las que faltan.
/// </summary>
public sealed class UninstallBatch(IAppUninstaller uninstaller)
{
    public async Task<IReadOnlyList<BatchUninstallResult>> RunAsync(
        IReadOnlyList<InstalledApp> apps,
        IProgress<BatchUninstallProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(apps);

        var results = new List<BatchUninstallResult>();
        for (var index = 0; index < apps.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var app = apps[index];
            if (!uninstaller.CanUninstall(app))
            {
                results.Add(new BatchUninstallResult(app, new UninstallResult(UninstallOutcome.Failed, ErrorMessage: "No se puede desinstalar desde Drydock.")));
                continue;
            }

            progress?.Report(new BatchUninstallProgress(index + 1, apps.Count, app));
            var result = await uninstaller.UninstallAsync(app, cancellationToken).ConfigureAwait(false);
            results.Add(new BatchUninstallResult(app, result));
        }

        return results;
    }

    /// <summary>Las apps del lote que se desinstalaron de verdad (a esas se les buscan residuos).</summary>
    public static IReadOnlyList<InstalledApp> Uninstalled(IReadOnlyList<BatchUninstallResult> results) =>
        results.Where(result => result.Result.Outcome is UninstallOutcome.Completed or UninstallOutcome.RebootRequired)
            .Select(result => result.App)
            .ToList();
}
