using System.Runtime.InteropServices;
using Drydock.Core.SafePoints;
using Drydock.Core.Updates;
using Microsoft.Management.Deployment;

namespace Drydock.Windows.WinGet;

/// <summary>
/// Descarga con WinGet el instalador de la versión que hay instalada (lo mismo que <c>winget download --version</c>).
/// WinGet comprueba que el archivo es el del manifiesto (su SHA-256) antes de dejarlo en la carpeta.
/// </summary>
public sealed class WinGetInstallerDownloader : IInstallerDownloader
{
    // Lo que WinGet deja junto al instalador y no es el instalador
    private static readonly string[] NotInstallers = [".yaml", ".yml", ".json", ".txt"];

    public Task<string?> DownloadAsync(string packageId, string version, string folder, InstallerChoice? installer, CancellationToken cancellationToken = default) =>
        Task.Run(() => RunAsync(packageId, version, folder, installer, cancellationToken), cancellationToken);

    private static async Task<string?> RunAsync(string packageId, string version, string folder, InstallerChoice? installer, CancellationToken cancellationToken)
    {
        try
        {
            var manager = WinGetFactory.CreatePackageManager();
            var catalog = WinGetSession.ConnectAll(manager, cancellationToken); // Se busca en el catálogo: puede que la app ya se esté desinstalando
            if (WinGetSession.FindById(catalog, packageId) is not { } package
                || WinGetSession.FindVersion(package, version) is not { } versionId)
            {
                return null; // Esa versión ya no está en el catálogo
            }

            Directory.CreateDirectory(folder);
            var options = WinGetFactory.CreateDownloadOptions();
            options.PackageVersionId = versionId;
            options.DownloadDirectory = folder;
            options.AcceptPackageAgreements = true; // El usuario ya aceptó desinstalar o actualizar esta app

            // El mismo instalador con el que está instalada: con otro, al reinstalar saldría otra app
            WinGetInstallerChoice.Apply(installer, type => options.InstallerType = type, scope => options.Scope = scope);

            var result = await manager.DownloadPackageAsync(package, options).AsTask(cancellationToken);
            if (result.Status != DownloadResultStatus.Ok)
            {
                return null;
            }

            return Directory.EnumerateFiles(folder)
                .Where(file => !NotInstallers.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase))
                .OrderByDescending(file => new FileInfo(file).Length)
                .FirstOrDefault();
        }
        catch (Exception exception) when (exception is COMException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            WinGetErrorLog.Write("descargar el instalador", exception);
            return null;
        }
    }
}
