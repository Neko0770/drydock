using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Drydock.Core.Actions;
using Drydock.Core.Apps;
using Drydock.Core.Icons;
using Windows.Management.Deployment;

namespace Drydock.Windows.Icons;

/// <summary>
/// Saca el icono de cada app: de su .exe, .dll o .ico (apps del registro) o el logo de la Store (apps MSIX).
/// Dónde buscarlo lo decide <see cref="IconLocator"/> en Core; aquí solo se lee y se convierte a PNG.
/// </summary>
public sealed class AppIconProvider(IFileProbe files) : IAppIconProvider
{
    public Task<byte[]?> GetIconPngAsync(InstalledApp app, int size, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(app);
        return app.Source == AppSource.Msix
            ? StoreLogoAsync(app, size)
            : Task.Run(() => FromFile(app, size), cancellationToken);
    }

    private byte[]? FromFile(InstalledApp app, int size)
    {
        if (IconLocator.Locate(app, files) is not { } location)
        {
            return null;
        }

        try
        {
            using var icon = string.Equals(Path.GetExtension(location.Path), ".ico", StringComparison.OrdinalIgnoreCase)
                ? new Icon(location.Path, size, size)
                : Icon.ExtractIcon(location.Path, location.Index, size) ?? Icon.ExtractAssociatedIcon(location.Path);
            if (icon is null)
            {
                return null;
            }

            using var bitmap = icon.ToBitmap();
            using var stream = new MemoryStream();
            bitmap.Save(stream, ImageFormat.Png);
            return stream.ToArray();
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or ExternalException or UnauthorizedAccessException)
        {
            return null; // Un icono roto no es un problema: se enseña la inicial
        }
    }

    private static async Task<byte[]?> StoreLogoAsync(InstalledApp app, int size)
    {
        if (string.IsNullOrEmpty(app.PackageFullName))
        {
            return null;
        }

        try
        {
            var package = new PackageManager().FindPackageForUser(string.Empty, app.PackageFullName);
            var entries = package is null ? null : await package.GetAppListEntriesAsync();
            var logo = entries?.FirstOrDefault()?.DisplayInfo.GetLogo(new global::Windows.Foundation.Size(size, size));
            if (logo is null)
            {
                return null;
            }

            using var source = await logo.OpenReadAsync();
            await using var input = source.AsStreamForRead();
            using var output = new MemoryStream();
            await input.CopyToAsync(output);
            return output.ToArray();
        }
        catch (Exception exception) when (exception is COMException or ArgumentException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
