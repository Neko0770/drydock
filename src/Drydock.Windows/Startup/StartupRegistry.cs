using System.Security;
using Drydock.Core.Startup;
using Microsoft.Win32;

namespace Drydock.Windows.Startup;

/// <summary>Lee lo que arranca con Windows y escribe los valores de <c>StartupApproved</c> (lo usan la app y el helper elevado).</summary>
public static class StartupRegistry
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Run32Key = @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run";

    public static IReadOnlyList<StartupEntry> Read()
    {
        var entries = new List<StartupEntry>();
        AddRun(entries, RegistryHive.CurrentUser, RunKey, StartupLocation.UserRun);
        AddRun(entries, RegistryHive.LocalMachine, RunKey, StartupLocation.MachineRun);
        AddRun(entries, RegistryHive.LocalMachine, Run32Key, StartupLocation.MachineRun32);
        AddFolder(entries, Environment.GetFolderPath(Environment.SpecialFolder.Startup), StartupLocation.UserFolder);
        AddFolder(entries, Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), StartupLocation.CommonFolder);
        return entries;
    }

    /// <summary>Activa o desactiva. Comprueba <see cref="StartupRules.Validate"/> y que la entrada exista: no se inventan valores.</summary>
    public static string? Apply(StartupChange change, DateTimeOffset now)
    {
        if (StartupRules.Validate(change) is { } reason)
        {
            return reason;
        }

        if (!Read().Any(entry => entry.Location == change.Location && string.Equals(entry.Name, change.Name, StringComparison.OrdinalIgnoreCase)))
        {
            return "Ese programa no está en el inicio de Windows.";
        }

        try
        {
            var hive = StartupRules.IsMachine(change.Location) ? RegistryHive.LocalMachine : RegistryHive.CurrentUser;
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var key = baseKey.CreateSubKey(StartupRules.ApprovedKey(change.Location), writable: true);
            key.SetValue(change.Name, StartupRules.ApprovedValue(change.Enable, now), RegistryValueKind.Binary);
            return null;
        }
        catch (Exception exception) when (exception is SecurityException or UnauthorizedAccessException or IOException)
        {
            return exception.Message;
        }
    }

    private static void AddRun(List<StartupEntry> entries, RegistryHive hive, string path, StartupLocation location)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var run = baseKey.OpenSubKey(path);
            if (run is null)
            {
                return;
            }

            using var approved = baseKey.OpenSubKey(StartupRules.ApprovedKey(location));
            foreach (var name in run.GetValueNames().Where(name => name.Length > 0))
            {
                entries.Add(new StartupEntry(location, name, run.GetValue(name)?.ToString(), StartupRules.IsEnabled(approved?.GetValue(name) as byte[])));
            }
        }
        catch (Exception exception) when (exception is SecurityException or UnauthorizedAccessException or IOException)
        {
            // Una zona sin permiso no impide leer las demás
        }
    }

    private static void AddFolder(List<StartupEntry> entries, string folder, StartupLocation location)
    {
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
        {
            return;
        }

        try
        {
            var hive = StartupRules.IsMachine(location) ? RegistryHive.LocalMachine : RegistryHive.CurrentUser;
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var approved = baseKey.OpenSubKey(StartupRules.ApprovedKey(location));
            foreach (var file in Directory.EnumerateFiles(folder).Where(file => !Path.GetFileName(file).Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)))
            {
                var name = Path.GetFileName(file);
                entries.Add(new StartupEntry(location, name, file, StartupRules.IsEnabled(approved?.GetValue(name) as byte[])));
            }
        }
        catch (Exception exception) when (exception is SecurityException or UnauthorizedAccessException or IOException)
        {
        }
    }
}
