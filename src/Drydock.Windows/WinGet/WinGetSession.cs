using Microsoft.Management.Deployment;

namespace Drydock.Windows.WinGet;

/// <summary>Conecta con el catálogo de WinGet que une lo instalado con los catálogos (winget, msstore…).</summary>
internal static class WinGetSession
{
    /// <summary>
    /// Catálogo «compuesto»: busca entre lo instalado y, para cada paquete, mira si algún catálogo lo tiene
    /// (así se sabe si hay versión nueva). Es lo mismo que hace <c>winget upgrade</c>.
    /// </summary>
    public static async Task<PackageCatalog> ConnectInstalledAsync(PackageManager manager, CancellationToken cancellationToken)
    {
        var options = WinGetFactory.CreateCompositeCatalogOptions();
        foreach (var catalog in manager.GetPackageCatalogs().ToArray())
        {
            options.Catalogs.Add(catalog);
        }

        options.CompositeSearchBehavior = CompositeSearchBehavior.LocalCatalogs;

        var composite = manager.CreateCompositePackageCatalog(options);
        var connection = await composite.ConnectAsync().AsTask(cancellationToken);
        if (connection.Status != ConnectResultStatus.Ok)
        {
            throw new InvalidOperationException($"WinGet: no se pudo conectar con los catálogos ({connection.Status}).");
        }

        return connection.PackageCatalog;
    }

    /// <summary>Busca un paquete instalado por su identificador exacto de WinGet.</summary>
    public static async Task<CatalogPackage?> FindInstalledAsync(PackageCatalog catalog, string packageId, CancellationToken cancellationToken)
    {
        var filter = WinGetFactory.CreatePackageMatchFilter();
        filter.Field = PackageMatchField.Id;
        filter.Option = PackageFieldMatchOption.EqualsCaseInsensitive;
        filter.Value = packageId;

        var options = WinGetFactory.CreateFindPackagesOptions();
        options.Filters.Add(filter);

        var result = await catalog.FindPackagesAsync(options).AsTask(cancellationToken);
        return result.Status == FindPackagesResultStatus.Ok
            ? result.Matches.ToArray().Select(match => match.CatalogPackage).FirstOrDefault()
            : null;
    }
}
