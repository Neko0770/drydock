using System.Globalization;
using System.Text.RegularExpressions;
using Drydock.Core.Apps;

namespace Drydock.Core.Inventory;

/// <summary>
/// Convierte una entrada cruda del registro en una <see cref="InstalledApp"/>, o la descarta.
/// Aquí viven las reglas de qué cuenta como "app": así se pueden probar sin Windows.
/// </summary>
public static partial class UninstallEntryParser
{
    // Tipos de entrada que son parches o actualizaciones de otra app, no apps.
    private static readonly string[] UpdateReleaseTypes = ["Update", "Hotfix", "Security Update", "Service Pack"];

    // Formatos de fecha que se encuentran en InstallDate (el oficial es yyyyMMdd, pero no todas las apps lo respetan).
    private static readonly string[] DateFormats = ["yyyyMMdd", "yyyy-MM-dd", "yyyy/MM/dd", "M/d/yyyy", "MM/dd/yyyy"];

    // Fechas fuera de este rango son basura (relojes mal puestos, valores por defecto…).
    private const int MinYear = 1990;
    private const int MaxYear = 2100;

    /// <summary>Devuelve la app, o <c>null</c> si la entrada no es una app (parche, entrada rota…).</summary>
    public static InstalledApp? Parse(RawUninstallEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var name = GetString(entry, "DisplayName");
        if (name is null)
        {
            return null; // Sin nombre, Windows tampoco la enseña
        }

        if (GetString(entry, "ParentKeyName") is not null || GetString(entry, "ParentDisplayName") is not null)
        {
            return null; // Es una actualización que cuelga de otra app
        }

        var releaseType = GetString(entry, "ReleaseType");
        if (releaseType is not null && UpdateReleaseTypes.Contains(releaseType, StringComparer.OrdinalIgnoreCase))
        {
            return null;
        }

        if (KbUpdateKeyName().IsMatch(entry.KeyName))
        {
            return null; // Actualizaciones de Windows (KB1234567)
        }

        var isWindowsInstaller = GetInt(entry, "WindowsInstaller") == 1;

        return new InstalledApp
        {
            Id = $"registry:{LocationToken(entry.Location)}:{entry.KeyName}",
            Name = name,
            Version = GetString(entry, "DisplayVersion") ?? VersionFromParts(entry),
            Publisher = GetString(entry, "Publisher"),
            InstallLocation = CleanPath(GetString(entry, "InstallLocation")),
            InstallDate = ParseInstallDate(GetValue(entry, "InstallDate")),
            EstimatedSizeBytes = ParseEstimatedSize(GetValue(entry, "EstimatedSize")),
            Source = AppSource.Registry,
            Scope = entry.Location == RegistryLocation.CurrentUser ? InstallScope.User : InstallScope.Machine,
            // Solo la clave WOW6432Node dice algo seguro: ahí van las apps de 32 bits
            Architecture = entry.Location == RegistryLocation.MachineWow6432 ? AppArchitecture.X86 : AppArchitecture.Unknown,
            IsSystemComponent = GetInt(entry, "SystemComponent") == 1,
            NoRemove = GetInt(entry, "NoRemove") == 1,
            UninstallCommand = GetString(entry, "UninstallString"),
            QuietUninstallCommand = GetString(entry, "QuietUninstallString"),
            DisplayIcon = GetString(entry, "DisplayIcon"),
            WindowsInstallerProductCode = isWindowsInstaller && IsBracedGuid(entry.KeyName) ? entry.KeyName.ToUpperInvariant() : null,
            UpdateInfoUrl = GetString(entry, "URLUpdateInfo"),
            AboutUrl = GetString(entry, "URLInfoAbout"),
            HelpUrl = GetString(entry, "HelpLink"),
        };
    }

    /// <summary>Interpreta <c>InstallDate</c>: texto en varios formatos o una marca de tiempo Unix.</summary>
    private static DateOnly? ParseInstallDate(object? value)
    {
        DateTime? date = value switch
        {
            string text when DateTime.TryParseExact(text.Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) => parsed,
            int seconds when seconds > 0 => DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime,
            long seconds when seconds > 0 && seconds < 253_402_300_800 => DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime,
            _ => null,
        };

        return date is { Year: >= MinYear and <= MaxYear } valid ? DateOnly.FromDateTime(valid) : null;
    }

    /// <summary>Interpreta <c>EstimatedSize</c>, que va en KB, y lo devuelve en bytes.</summary>
    private static long? ParseEstimatedSize(object? value)
    {
        long kilobytes = value switch
        {
            int dword => unchecked((uint)dword), // Un DWORD no tiene signo: los valores grandes llegan como int negativo
            long qword => qword,
            string text when long.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) => parsed,
            _ => 0,
        };

        return kilobytes > 0 ? kilobytes * 1024 : null;
    }

    private static string? VersionFromParts(RawUninstallEntry entry)
    {
        var major = GetInt(entry, "VersionMajor");
        if (major is null)
        {
            return null;
        }

        var minor = GetInt(entry, "VersionMinor") ?? 0;
        return string.Create(CultureInfo.InvariantCulture, $"{major}.{minor}");
    }

    private static string? CleanPath(string? path)
    {
        var cleaned = path?.Trim().Trim('"').Trim();
        if (string.IsNullOrEmpty(cleaned))
        {
            return null;
        }

        // Quita la barra final (salvo en una raíz como "C:\") para que dos rutas iguales se comparen igual
        return cleaned.Length > 3 ? cleaned.TrimEnd('\\', '/') : cleaned;
    }

    private static bool IsBracedGuid(string text) =>
        text.StartsWith('{') && text.EndsWith('}') && Guid.TryParse(text, out _);

    private static string LocationToken(RegistryLocation location) => location switch
    {
        RegistryLocation.MachineNative => "HKLM64",
        RegistryLocation.MachineWow6432 => "HKLM32",
        RegistryLocation.CurrentUser => "HKCU",
        _ => throw new ArgumentOutOfRangeException(nameof(location), location, null),
    };

    private static object? GetValue(RawUninstallEntry entry, string name)
    {
        if (entry.Values.TryGetValue(name, out var value))
        {
            return value;
        }

        // Los nombres del registro no distinguen mayúsculas: por si el diccionario sí lo hace
        foreach (var pair in entry.Values)
        {
            if (string.Equals(pair.Key, name, StringComparison.OrdinalIgnoreCase))
            {
                return pair.Value;
            }
        }

        return null;
    }

    private static string? GetString(RawUninstallEntry entry, string name) =>
        GetValue(entry, name) is string text && !string.IsNullOrWhiteSpace(text) ? text.Trim() : null;

    private static int? GetInt(RawUninstallEntry entry, string name) => GetValue(entry, name) switch
    {
        int dword => dword,
        long qword when qword is >= int.MinValue and <= int.MaxValue => (int)qword,
        string text when int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) => parsed,
        _ => null,
    };

    [GeneratedRegex(@"^KB\d{6,8}$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex KbUpdateKeyName();
}
