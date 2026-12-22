using System.Runtime.InteropServices;
using System.Security;
using System.Security.Principal;
using System.Text;
using Drydock.Core.LastUse;
using Microsoft.Win32;

namespace Drydock.Windows.LastUse;

/// <summary>
/// Lee BAM (Background Activity Moderator): Windows apunta en <c>HKLM\SYSTEM\...\bam\State\UserSettings\&lt;SID&gt;</c> cuándo
/// se ejecutó cada programa por última vez. Las rutas vienen como <c>\Device\HarddiskVolume3\...</c> y se pasan a letra de unidad.
/// En muchos PC solo se puede leer como administrador: entonces lo lee el helper elevado (último uso preciso).
/// </summary>
public static class BamReader
{
    private static readonly string[] Roots =
    [
        @"SYSTEM\CurrentControlSet\Services\bam\State\UserSettings",
        @"SYSTEM\CurrentControlSet\Services\bam\UserSettings", // Windows 10 antiguos
    ];

    /// <summary>El SID del usuario actual (el helper lee el BAM de este usuario, no el suyo).</summary>
    public static string? CurrentUserSid() => WindowsIdentity.GetCurrent().User?.Value;

    /// <summary>Lee el BAM de un usuario; si Windows no deja, devuelve una lista vacía.</summary>
    public static IReadOnlyList<LastUseSignal> Read(string? sid)
    {
        var signals = new List<LastUseSignal>();
        if (sid is null || !IsValidSid(sid))
        {
            return signals;
        }

        var volumes = VolumeMap();
        foreach (var root in Roots)
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
                using var key = baseKey.OpenSubKey($@"{root}\{sid}");
                if (key is null)
                {
                    continue;
                }

                foreach (var name in key.GetValueNames())
                {
                    if (key.GetValue(name) is byte[] { Length: >= 8 } data
                        && ToDrivePath(name, volumes) is { } path
                        && BitConverter.ToInt64(data, 0) is > 0 and var fileTime)
                    {
                        signals.Add(new LastUseSignal(LastUseSource.Bam, LastUseKeyKind.ExecutablePath, path, new DateTimeOffset(DateTime.FromFileTimeUtc(fileTime), TimeSpan.Zero)));
                    }
                }

                break;
            }
            catch (Exception exception) when (exception is SecurityException or UnauthorizedAccessException or IOException or ArgumentOutOfRangeException)
            {
                // Sin permiso: el último uso preciso lo leerá como administrador
            }
        }

        return signals;
    }

    /// <summary>Un SID de verdad (S-1-5-21-…): lo que llega al helper por la tubería se comprueba antes de usarlo.</summary>
    public static bool IsValidSid(string sid) =>
        sid.Length is > 4 and < 200 && sid.StartsWith("S-1-", StringComparison.Ordinal) && sid.All(c => char.IsAsciiDigit(c) || c is '-' or 'S');

    // «\Device\HarddiskVolume3\Program Files\app.exe» → «C:\Program Files\app.exe»
    private static string? ToDrivePath(string devicePath, IReadOnlyDictionary<string, string> volumes)
    {
        foreach (var (device, drive) in volumes)
        {
            if (devicePath.StartsWith(device + @"\", StringComparison.OrdinalIgnoreCase))
            {
                return drive + devicePath[device.Length..];
            }
        }

        return null;
    }

    private static Dictionary<string, string> VolumeMap()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var buffer = new StringBuilder(1024);
        foreach (var drive in DriveInfo.GetDrives().Select(drive => drive.Name.TrimEnd('\\')))
        {
            if (QueryDosDevice(drive, buffer, buffer.Capacity) > 0)
            {
                map[buffer.ToString()] = drive;
            }
        }

        return map;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int QueryDosDevice(string deviceName, StringBuilder targetPath, int maxLength);
}
