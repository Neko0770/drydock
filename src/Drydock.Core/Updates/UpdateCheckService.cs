using Drydock.Core.Apps;

namespace Drydock.Core.Updates;

/// <summary>Resultado de buscar actualizaciones.</summary>
/// <param name="Status">Si WinGet se pudo leer. Si no, <paramref name="Updates"/> está vacía y el resto de Drydock sigue funcionando.</param>
/// <param name="PackagesRead">Cuántos paquetes instalados con versión en un catálogo ha leído WinGet (sirve para ver si la lectura funciona).</param>
/// <param name="Links">Qué paquete de WinGet es cada app (todas las que WinGet conoce, no solo las que tienen actualización).</param>
public sealed record UpdateCheckResult(WinGetReadStatus Status, IReadOnlyList<PackageUpdate> Updates, string? ErrorMessage = null, int PackagesRead = 0, IReadOnlyList<PackageLink>? Links = null);

/// <summary>
/// Busca actualizaciones: lee WinGet, lee las reglas del usuario y deja que <see cref="UpdateFinder"/> decida.
/// Un fallo de WinGet nunca llega como excepción: llega como estado, para avisar sin romper nada.
/// </summary>
public sealed class UpdateCheckService(IPackageCatalog catalog, IUpdateRuleStore rules)
{
    /// <summary>Dónde instalar WinGet si falta (App Installer en la Microsoft Store).</summary>
    public const string AppInstallerStoreUri = "ms-windows-store://pdp/?productid=9NBLGGH4NNS1";

    public async Task<UpdateCheckResult> CheckAsync(IReadOnlyList<InstalledApp> apps, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(apps);

        WinGetReadResult read;
        try
        {
            read = await catalog.GetInstalledPackagesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return new UpdateCheckResult(WinGetReadStatus.Failed, [], exception.Message);
        }

        if (read.Status != WinGetReadStatus.Ok)
        {
            return new UpdateCheckResult(read.Status, [], read.ErrorMessage);
        }

        var userRules = await rules.LoadAsync(cancellationToken).ConfigureAwait(false);
        return new UpdateCheckResult(WinGetReadStatus.Ok, UpdateFinder.Find(apps, read.Packages, userRules), PackagesRead: read.Packages.Count, Links: UpdateFinder.Links(apps, read.Packages));
    }
}
