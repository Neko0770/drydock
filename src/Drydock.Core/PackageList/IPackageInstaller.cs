using Drydock.Core.Updates;

namespace Drydock.Core.PackageList;

/// <summary>Instala un paquete de WinGet que no está instalado (al importar una lista).</summary>
public interface IPackageInstaller
{
    Task<UpdateResult> InstallAsync(ListedPackage package, CancellationToken cancellationToken = default);
}
