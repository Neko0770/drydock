using Drydock.Core.Apps;
using Drydock.Core.Updates;

namespace Drydock.Core.SafePoints;

/// <summary>
/// Lo que se sabe ahora mismo de las apps instaladas y de su paquete de WinGet. La interfaz lo pone al día
/// al leer las apps y al buscar actualizaciones; los puntos seguros lo consultan.
/// </summary>
/// <remarks>Solo se conoce el paquete de las apps que tienen actualización: de las demás no se guarda el instalador.</remarks>
public sealed class SafePointLinks
{
    private readonly Lock _lock = new();
    private IReadOnlyList<InstalledApp> _apps = [];
    private Dictionary<string, PackageUpdate> _byApp = [];
    private Dictionary<string, PackageUpdate> _byPackage = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<InstalledApp> Apps
    {
        get
        {
            lock (_lock)
            {
                return _apps;
            }
        }
    }

    public void SetApps(IReadOnlyList<InstalledApp> apps)
    {
        ArgumentNullException.ThrowIfNull(apps);
        lock (_lock)
        {
            _apps = apps;
        }
    }

    public void SetUpdates(IEnumerable<PackageUpdate> updates)
    {
        ArgumentNullException.ThrowIfNull(updates);
        var list = updates.ToList();
        lock (_lock)
        {
            _byApp = list.Where(update => update.AppId is not null).GroupBy(update => update.AppId!).ToDictionary(group => group.Key, group => group.First());
            _byPackage = list.GroupBy(update => update.PackageId, StringComparer.OrdinalIgnoreCase).ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        }
    }

    /// <summary>El paquete de WinGet de una app y la versión que WinGet cree que está instalada.</summary>
    public PackageUpdate? PackageFor(InstalledApp app)
    {
        ArgumentNullException.ThrowIfNull(app);
        lock (_lock)
        {
            return _byApp.GetValueOrDefault(app.Id);
        }
    }

    /// <summary>La app que corresponde a un paquete de WinGet.</summary>
    public InstalledApp? AppFor(string packageId)
    {
        lock (_lock)
        {
            return _byPackage.TryGetValue(packageId, out var update) && update.AppId is { } appId
                ? _apps.FirstOrDefault(app => app.Id == appId)
                : null;
        }
    }
}
