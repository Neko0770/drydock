using System.Runtime.InteropServices;
using Microsoft.Management.Deployment;

namespace Drydock.Windows.WinGet;

/// <summary>Conecta con el catálogo de WinGet que une lo instalado con los catálogos (winget, msstore…).</summary>
internal static class WinGetSession
{
    // ERROR_KEY_DELETED: el servidor de WinGet (WindowsPackageManagerServer) usa una clave del registro que Windows
    // ya ha cerrado. No es cosa de Drydock: pasa también con el módulo de PowerShell y se arregla reiniciando ese servidor
    private const string KeyDeletedCode = "0x800703FA";

    private const string KeyDeletedHint =
        " WinGet se ha quedado en mal estado: reinicia el PC o, en PowerShell, ejecuta «Stop-Process -Name WindowsPackageManagerServer» y vuelve a buscar.";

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
        var working = new List<PackageCatalogReference>();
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
                working.Add(catalog);
            }
            else
            {
                failures.Add($"{catalog.Info.Name}: {Describe(test)}");
            }
        }

        if (working.Count == 0)
        {
            throw new InvalidOperationException($"WinGet: no responde ningún catálogo ({string.Join(", ", failures)})." + HintFor(failures));
        }

        // Primero todos juntos (como «winget upgrade»). Si WinGet no puede unirlos (en la 0.1.0 instalada pasaba con
        // CatalogError), se prueba con cada catálogo solo, empezando por «winget», para no quedarse sin actualizaciones
        var attempts = new List<IReadOnlyList<PackageCatalogReference>> { working };
        attempts.AddRange(working
            .OrderByDescending(catalog => string.Equals(catalog.Info.Name, "winget", StringComparison.OrdinalIgnoreCase))
            .Where(_ => working.Count > 1)
            .Select(catalog => new[] { catalog }));

        var errors = new List<string>();
        foreach (var catalogs in attempts)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var options = WinGetFactory.CreateCompositeCatalogOptions();
            foreach (var catalog in catalogs)
            {
                options.Catalogs.Add(catalog);
            }

            options.CompositeSearchBehavior = behavior;
            var composite = manager.CreateCompositePackageCatalog(options);
            var connection = composite.Connect();

            // Que el recolector de basura no suelte nada de esto mientras WinGet trabaja con ello (en Release lo hace antes)
            GC.KeepAlive(options);
            GC.KeepAlive(catalogs);
            GC.KeepAlive(manager);

            if (connection.Status == ConnectResultStatus.Ok)
            {
                if (errors.Count > 0)
                {
                    WinGetErrorLog.Write("unir los catálogos", new InvalidOperationException(string.Join(" | ", errors)));
                }

                return connection.PackageCatalog;
            }

            errors.Add($"{string.Join("+", catalogs.Select(catalog => catalog.Info.Name))}: {Describe(connection)}");
        }

        var all = failures.Concat(errors).ToList();
        throw new InvalidOperationException($"WinGet: no se pudo conectar con los catálogos ({string.Join("; ", all)})." + HintFor(all));
    }

    private static string HintFor(IEnumerable<string> messages) =>
        messages.Any(message => message.Contains(KeyDeletedCode, StringComparison.OrdinalIgnoreCase)) ? KeyDeletedHint : string.Empty;

    // El estado y, si WinGet lo da, el código de error de verdad (para poder buscarlo)
    private static string Describe(ConnectResult result)
    {
        try
        {
            return result.ExtendedErrorCode is { } error
                ? $"{result.Status}, 0x{error.HResult:X8} {error.Message}"
                : result.Status.ToString();
        }
        catch (Exception exception) when (exception is COMException or InvalidCastException)
        {
            return result.Status.ToString(); // Versiones antiguas de WinGet no tienen ExtendedErrorCode
        }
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
