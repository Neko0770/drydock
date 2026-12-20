namespace Drydock.Core.Updates;

/// <summary>Lee de WinGet los paquetes instalados que tienen una versión en algún catálogo.</summary>
public interface IPackageCatalog
{
    Task<WinGetReadResult> GetInstalledPackagesAsync(CancellationToken cancellationToken = default);
}
