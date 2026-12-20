using System.Runtime.InteropServices;
using Microsoft.Management.Deployment;

namespace Drydock.Windows.WinGet;

/// <summary>Conecta con el catálogo de WinGet que une lo instalado con los catálogos (winget, msstore…).</summary>
internal static class WinGetSession
{
    /// <summary>
    /// Catálogo «compuesto»: busca entre lo instalado y, para cada paquete, mira si algún catálogo lo tiene
    /// (así se sabe si hay versión nueva). Es lo mismo que hace <c>winget upgrade</c>.
    /// </summary>
    /// <remarks>
    /// Se usan las versiones síncronas (<c>Connect</c>, <c>FindPackages</c>), como el módulo de PowerShell:
    /// las asíncronas devuelven objetos (<c>IAsyncOperation</c>) que tienen que viajar entre procesos y fallaban
    /// con «Interface not registered». Quien llama ya está fuera del hilo de la interfaz.
    /// </remarks>
    public static PackageCatalog ConnectInstalled(PackageManager manager, CancellationToken cancellationToken) =>
        Connect(manager, CompositeSearchBehavior.LocalCatalogs, cancellationToken);

    /// <summary>
    /// Igual, pero buscando también en los catálogos lo que no está instalado (para volver a instalar una app al deshacer).
    /// </summary>
    public static PackageCatalog ConnectAll(PackageManager manager, CancellationToken cancellationToken) =>
        Connect(manager, CompositeSearchBehavior.RemotePackagesFromAllCatalogs, cancellationToken);

    private static PackageCatalog Connect(PackageManager manager, CompositeSearchBehavior behavior, CancellationToken cancellationToken)
    {
        // Se prueba cada catálogo por separado: si uno falla (sin red, acuerdos de la Store sin aceptar…),
        // se sigue con los demás en vez de quedarse sin nada
        var options = WinGetFactory.CreateCompositeCatalogOptions();
        var failures = new List<string>();
        foreach (var catalog in manager.GetPackageCatalogs().ToArray())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (IsExplicit(catalog))
            {
                continue; // Catálogos «explícitos» (p. ej. el de fuentes): winget solo los usa si se piden por nombre
            }

            var test = catalog.Connect();
            if (test.Status == ConnectResultStatus.Ok)
            {
                options.Catalogs.Add(catalog);
            }
            else
            {
                failures.Add($"{catalog.Info.Name}: {test.Status}");
            }
        }

        if (options.Catalogs.Count == 0)
        {
            throw new InvalidOperationException($"WinGet: no responde ningún catálogo ({string.Join(", ", failures)}).");
        }

        options.CompositeSearchBehavior = behavior;

        var composite = manager.CreateCompositePackageCatalog(options);
        var connection = composite.Connect();
        if (connection.Status != ConnectResultStatus.Ok)
        {
            throw new InvalidOperationException($"WinGet: no se pudo conectar con los catálogos ({connection.Status}).");
        }

        return connection.PackageCatalog;
    }

    /// <summary>Busca un paquete por su identificador exacto de WinGet (en lo que mire el catálogo).</summary>
    public static CatalogPackage? FindById(PackageCatalog catalog, string packageId)
    {
        var filter = WinGetFactory.CreatePackageMatchFilter();
        filter.Field = PackageMatchField.Id;
        filter.Option = PackageFieldMatchOption.EqualsCaseInsensitive;
        filter.Value = packageId;

        var options = WinGetFactory.CreateFindPackagesOptions();
        options.Filters.Add(filter);

        var result = catalog.FindPackages(options);
        return result.Status == FindPackagesResultStatus.Ok
            ? result.Matches.ToArray().Select(match => match.CatalogPackage).FirstOrDefault()
            : null;
    }

    /// <summary>La versión exacta entre las que ofrece el catálogo, o <c>null</c> si ya no está.</summary>
    public static PackageVersionId? FindVersion(CatalogPackage package, string version) =>
        package.AvailableVersions.ToArray().FirstOrDefault(available => string.Equals(available.Version, version, StringComparison.OrdinalIgnoreCase));

    // Las versiones antiguas de WinGet no tienen «Explicit»: si falla, se trata como un catálogo normal
    private static bool IsExplicit(PackageCatalogReference catalog)
    {
        try
        {
            return catalog.Info.Explicit;
        }
        catch (Exception exception) when (exception is COMException or InvalidCastException)
        {
            return false;
        }
    }
}
