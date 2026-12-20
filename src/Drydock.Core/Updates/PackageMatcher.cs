using Drydock.Core.Apps;
using Drydock.Core.Text;

namespace Drydock.Core.Updates;

/// <summary>
/// Encuentra la app de Drydock que corresponde a cada paquete de WinGet.
/// Primero por datos únicos (clave del registro, código MSI, familia MSIX); si no hay, por nombre y editor,
/// pero solo cuando una única app encaja: ante la duda, mejor no cruzar que cruzar mal.
/// </summary>
public sealed class PackageMatcher
{
    private const string RegistryPrefix = "registry:";
    private const string MsixPrefix = "msix:";

    private readonly Dictionary<string, InstalledApp> _byExactKey = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<InstalledApp>> _byName = new(StringComparer.Ordinal);

    public PackageMatcher(IEnumerable<InstalledApp> apps)
    {
        ArgumentNullException.ThrowIfNull(apps);

        foreach (var app in apps)
        {
            foreach (var key in ExactKeys(app))
            {
                _byExactKey.TryAdd(key, app); // Si dos apps comparten clave, se queda la primera
            }

            var name = TextNormalizer.Normalize(app.Name);
            if (name.Length > 0)
            {
                if (!_byName.TryGetValue(name, out var list))
                {
                    _byName[name] = list = [];
                }

                list.Add(app);
            }
        }
    }

    /// <summary>Devuelve la app del paquete (o <c>null</c>) y cómo se ha encontrado.</summary>
    public (InstalledApp? App, PackageMatchKind Kind) Find(WinGetPackageInfo package)
    {
        ArgumentNullException.ThrowIfNull(package);

        foreach (var code in package.ProductCodes.Concat(package.PackageFamilyNames))
        {
            if (!string.IsNullOrWhiteSpace(code) && _byExactKey.TryGetValue(code.Trim(), out var exact))
            {
                return (exact, PackageMatchKind.Exact);
            }
        }

        if (!_byName.TryGetValue(TextNormalizer.Normalize(package.Name), out var sameName))
        {
            return (null, PackageMatchKind.None);
        }

        // Con el mismo nombre, el editor tiene que coincidir (si los dos lo dicen)
        var publisher = TextNormalizer.Normalize(package.Publisher);
        var candidates = sameName
            .Where(app => publisher.Length == 0
                || TextNormalizer.Normalize(app.Publisher) is var appPublisher && (appPublisher.Length == 0 || appPublisher == publisher))
            .ToList();

        return candidates.Count == 1 ? (candidates[0], PackageMatchKind.NameAndPublisher) : (null, PackageMatchKind.None);
    }

    // Datos que identifican una app sin dudas, con el mismo formato que usa WinGet
    private static IEnumerable<string> ExactKeys(InstalledApp app)
    {
        if (app.Id.StartsWith(RegistryPrefix, StringComparison.Ordinal))
        {
            // registry:HKLM64:<clave>: WinGet usa el nombre de la clave como código de producto
            var separator = app.Id.IndexOf(':', RegistryPrefix.Length);
            if (separator > 0 && separator < app.Id.Length - 1)
            {
                yield return app.Id[(separator + 1)..];
            }
        }
        else if (app.Id.StartsWith(MsixPrefix, StringComparison.Ordinal) && app.Id.Length > MsixPrefix.Length)
        {
            yield return app.Id[MsixPrefix.Length..];
        }

        if (!string.IsNullOrWhiteSpace(app.WindowsInstallerProductCode))
        {
            yield return app.WindowsInstallerProductCode;
        }
    }
}
