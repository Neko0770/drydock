namespace Drydock.Core.SafePoints;

/// <summary>Descarga el instalador de una versión concreta de un paquete de WinGet (sin instalarlo).</summary>
public interface IInstallerDownloader
{
    /// <summary>Lo deja en <paramref name="folder"/> y devuelve la ruta del instalador, o <c>null</c> si no se pudo.</summary>
    Task<string?> DownloadAsync(string packageId, string version, string folder, CancellationToken cancellationToken = default);
}
