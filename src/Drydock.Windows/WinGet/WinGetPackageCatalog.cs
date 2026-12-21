using System.Runtime.InteropServices;
using Drydock.Core.Updates;
using Microsoft.Management.Deployment;

namespace Drydock.Windows.WinGet;

/// <summary>
/// Lee de WinGet los paquetes instalados que también están en un catálogo, con su versión nueva.
/// Solo lee datos crudos: qué cuenta como actualización lo decide <c>UpdateFinder</c> en Core.
/// </summary>
public sealed class WinGetPackageCatalog : Drydock.Core.Updates.IPackageCatalog // WinGet tiene otra interfaz con el mismo nombre
{
    public Task<WinGetReadResult> GetInstalledPackagesAsync(CancellationToken cancellationToken = default) =>
        Task.Run(() => Read(cancellationToken), cancellationToken); // La API COM bloquea: fuera del hilo de la interfaz

    private static WinGetReadResult Read(CancellationToken cancellationToken)
    {
        PackageManager manager;
        try
        {
            manager = WinGetFactory.CreatePackageManager();
        }
        catch (Exception exception) when (WinGetFactory.IsNotInstalled(exception))
        {
            return WinGetReadResult.NotInstalled();
        }
        catch (COMException exception)
        {
            return WinGetReadResult.Failed(Describe("crear el gestor", exception));
        }

        try
        {
            var catalog = WinGetSession.ConnectInstalled(manager, cancellationToken);
            // Todos los paquetes instalados: un filtro «el Id empieza por nada» los pide de forma explícita
            var everything = WinGetFactory.CreatePackageMatchFilter();
            everything.Field = PackageMatchField.Id;
            everything.Option = PackageFieldMatchOption.StartsWithCaseInsensitive;
            everything.Value = string.Empty;
            var options = WinGetFactory.CreateFindPackagesOptions();
            options.Filters.Add(everything);

            var result = catalog.FindPackages(options);
            if (result.Status != FindPackagesResultStatus.Ok)
            {
                return WinGetReadResult.Failed($"WinGet: la búsqueda falló ({result.Status}).");
            }

            var packages = new List<WinGetPackageInfo>();
            foreach (var match in result.Matches.ToArray())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (ReadPackage(match.CatalogPackage) is { } package)
                {
                    packages.Add(package);
                }
            }

            return new WinGetReadResult(WinGetReadStatus.Ok, packages);
        }
        catch (Exception exception) when (exception is COMException or InvalidOperationException)
        {
            return WinGetReadResult.Failed(Describe("leer los paquetes", exception));
        }
    }

    // Mensaje con el paso y el código del error (0x…), para poder buscarlo si vuelve a fallar
    private static string Describe(string step, Exception exception) =>
        $"WinGet ({step}): {exception.Message} (0x{exception.HResult:X8})";

    private static WinGetPackageInfo? ReadPackage(CatalogPackage package)
    {
        var installed = package.InstalledVersion;
        var available = package.DefaultInstallVersion;
        if (installed is null || available is null)
        {
            return null; // Sin versión en un catálogo, WinGet no puede actualizarlo
        }

        var installedVersion = UpdateFinder.KnownVersion(installed.Version);
        var offered = package.IsUpdateAvailable || installedVersion is null;

        // Las notas de versión piden descargar el manifiesto: solo para lo que se va a ofrecer
        string? releaseNotes = null;
        string? releaseNotesUrl = null;
        if (offered)
        {
            try
            {
                var metadata = available.GetCatalogPackageMetadata();
                releaseNotes = metadata.ReleaseNotes;
                releaseNotesUrl = metadata.ReleaseNotesUrl;
            }
            catch (COMException)
            {
                // Sin notas no pasa nada: se ofrece igual
            }
        }

        var (installerType, scope) = WinGetInstallerChoice.Read(installed);
        return new WinGetPackageInfo
        {
            InstallerType = installerType,
            InstalledScope = scope,
            Id = package.Id,
            Name = package.Name,
            CatalogName = available.PackageCatalog?.Info?.Name ?? "winget",
            Publisher = installed.Publisher,
            InstalledVersion = installed.Version,
            AvailableVersion = available.Version,
            IsUpdateAvailable = package.IsUpdateAvailable,
            ProductCodes = installed.ProductCodes.ToArray(),
            PackageFamilyNames = installed.PackageFamilyNames.ToArray(),
            ReleaseNotes = releaseNotes,
            ReleaseNotesUrl = releaseNotesUrl,
        };
    }
}
