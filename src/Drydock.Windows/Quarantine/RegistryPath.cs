using Microsoft.Win32;

namespace Drydock.Windows.Quarantine;

/// <summary>Convierte una ruta del registro como la escribe Drydock (<c>HKLM\SOFTWARE\X</c>) en algo que se puede abrir.</summary>
internal sealed record RegistryPath(RegistryHive Hive, string SubKey)
{
    public static RegistryPath? Parse(string path)
    {
        var text = path.Trim().TrimEnd('\\');
        var separator = text.IndexOf('\\', StringComparison.Ordinal);
        if (separator <= 0 || separator == text.Length - 1)
        {
            return null;
        }

        var hive = text[..separator].ToUpperInvariant() switch
        {
            "HKLM" or "HKEY_LOCAL_MACHINE" => RegistryHive.LocalMachine,
            "HKCU" or "HKEY_CURRENT_USER" => RegistryHive.CurrentUser,
            _ => (RegistryHive?)null,
        };
        return hive is null ? null : new RegistryPath(hive.Value, text[(separator + 1)..]);
    }

    /// <summary>La vista de 64 bits: así <c>SOFTWARE\WOW6432Node</c> se ve con su nombre real.</summary>
    public RegistryKey OpenBase() => RegistryKey.OpenBaseKey(Hive, RegistryView.Registry64);

    public bool Exists()
    {
        using var baseKey = OpenBase();
        using var key = baseKey.OpenSubKey(SubKey);
        return key is not null;
    }

    public void DeleteTree()
    {
        using var baseKey = OpenBase();
        baseKey.DeleteSubKeyTree(SubKey, throwOnMissingSubKey: false);
    }
}
