using System.Security;
using Drydock.Core.Apps;
using Drydock.Core.Inventory;
using Microsoft.Win32;

namespace Drydock.Windows.Inventory;

/// <summary>
/// Lee los programas clásicos de las tres claves <c>Uninstall</c> del registro.
/// Solo lee los valores tal cual; qué significan lo decide <see cref="UninstallEntryParser"/> en Core.
/// </summary>
public sealed class RegistryAppSource : IAppSource
{
    private const string UninstallKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";

    private readonly IReadOnlyList<UninstallKey> _keys;

    public RegistryAppSource()
        : this(DefaultKeys())
    {
    }

    /// <summary>Para los tests: leer de otras claves en lugar de las de Windows.</summary>
    internal RegistryAppSource(IReadOnlyList<UninstallKey> keys)
    {
        _keys = keys;
    }

    public string Name => "Registry";

    public Task<IReadOnlyList<InstalledApp>> GetInstalledAppsAsync(CancellationToken cancellationToken = default) =>
        Task.Run(() => ReadAll(cancellationToken), cancellationToken);

    private IReadOnlyList<InstalledApp> ReadAll(CancellationToken cancellationToken)
    {
        var apps = new List<InstalledApp>();
        foreach (var key in _keys)
        {
            foreach (var entry in ReadEntries(key, cancellationToken))
            {
                if (UninstallEntryParser.Parse(entry) is { } app)
                {
                    apps.Add(app);
                }
            }
        }

        return apps;
    }

    private static IReadOnlyList<UninstallKey> DefaultKeys()
    {
        var keys = new List<UninstallKey>
        {
            new(RegistryHive.LocalMachine, RegistryView.Registry64, RegistryLocation.MachineNative, UninstallKeyPath),
        };

        // En Windows de 64 bits, las apps de 32 bits se registran aparte (WOW6432Node)
        if (Environment.Is64BitOperatingSystem)
        {
            keys.Add(new(RegistryHive.LocalMachine, RegistryView.Registry32, RegistryLocation.MachineWow6432, UninstallKeyPath));
        }

        keys.Add(new(RegistryHive.CurrentUser, RegistryView.Default, RegistryLocation.CurrentUser, UninstallKeyPath));
        return keys;
    }

    private static IEnumerable<RawUninstallEntry> ReadEntries(UninstallKey key, CancellationToken cancellationToken)
    {
        using var baseKey = RegistryKey.OpenBaseKey(key.Hive, key.View);
        using var uninstallKey = baseKey.OpenSubKey(key.Path);
        if (uninstallKey is null)
        {
            yield break; // La clave no existe (por ejemplo, nadie ha instalado nada solo para este usuario)
        }

        foreach (var keyName in uninstallKey.GetSubKeyNames())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (TryReadEntry(uninstallKey, keyName, key.Location) is { } entry)
            {
                yield return entry;
            }
        }
    }

    private static RawUninstallEntry? TryReadEntry(RegistryKey uninstallKey, string keyName, RegistryLocation location)
    {
        try
        {
            using var key = uninstallKey.OpenSubKey(keyName);
            if (key is null)
            {
                return null;
            }

            var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            foreach (var valueName in key.GetValueNames())
            {
                values[valueName] = key.GetValue(valueName);
            }

            return new RawUninstallEntry { Location = location, KeyName = keyName, Values = values };
        }
        catch (Exception exception) when (exception is SecurityException or UnauthorizedAccessException or IOException)
        {
            return null; // Una clave protegida o rota no debe impedir leer las demás
        }
    }

    /// <summary>Una clave <c>Uninstall</c> concreta: qué rama del registro, qué vista (32/64 bits) y qué ruta.</summary>
    internal sealed record UninstallKey(RegistryHive Hive, RegistryView View, RegistryLocation Location, string Path);
}
