using Drydock.Core.Apps;
using Drydock.Core.Updates;

namespace Drydock.Core.SafePoints;

/// <summary>
/// Lo que se sabe ahora mismo de las apps instaladas y de su paquete de WinGet. La interfaz lo pone al día
/// al leer las apps y al buscar actualizaciones; los puntos seguros lo consultan.
/// </summary>
public sealed class SafePointLinks
{
    private readonly Lock _lock = new();
    private IReadOnlyList<InstalledApp> _apps = [];
    private Dictionary<string, PackageLink> _byApp = [];
    private Dictionary<string, PackageLink> _byPackage = new(StringComparer.OrdinalIgnoreCase);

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

    /// <summary>Qué paquete es cada app (sale de cada búsqueda de actualizaciones).</summary>
    public void SetLinks(IEnumerable<PackageLink> links)
    {
        ArgumentNullException.ThrowIfNull(links);
        var list = links.ToList();
        lock (_lock)
        {
            _byApp = list.GroupBy(link => link.AppId).ToDictionary(group => group.Key, group => group.First());
            _byPackage = list.GroupBy(link => link.PackageId, StringComparer.OrdinalIgnoreCase).ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        }
    }

    /// <summary>Lo mismo a partir de las actualizaciones (solo las que tienen app).</summary>
    public void SetUpdates(IEnumerable<PackageUpdate> updates)
    {
        ArgumentNullException.ThrowIfNull(updates);
        SetLinks(updates.Where(update => update.AppId is not null).Select(update => new PackageLink(update.AppId!, update.PackageId, update.InstalledVersion)));
    }

    /// <summary>Todos los paquetes que se conocen (para exportar la lista e importar sin repetir).</summary>
    public IReadOnlyList<PackageLink> All
    {
        get
        {
            lock (_lock)
            {
                return _byApp.Values.ToList();
            }
        }
    }

    /// <summary>El paquete de WinGet de una app y la versión que WinGet cree que está instalada.</summary>
    public PackageLink? PackageFor(InstalledApp app)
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
            return _byPackage.TryGetValue(packageId, out var link)
                ? _apps.FirstOrDefault(app => app.Id == link.AppId)
                : null;
        }
    }
}
