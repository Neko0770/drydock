using Drydock.Core.Updates;

namespace Drydock.Core.SafePoints;

/// <summary>Descarga el instalador de una versión concreta de un paquete de WinGet (sin instalarlo).</summary>
public interface IInstallerDownloader
{
    /// <summary>Lo deja en <paramref name="folder"/> y devuelve la ruta del instalador, o <c>null</c> si no se pudo.</summary>
    /// <param name="installer">El mismo tipo de instalador con el que se instaló, si se sabe.</param>
    Task<string?> DownloadAsync(string packageId, string version, string folder, InstallerChoice? installer, CancellationToken cancellationToken = default);
}
