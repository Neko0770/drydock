using Drydock.Core.Apps;
using Drydock.Core.Leftovers;
using Drydock.Windows.Leftovers;
using Microsoft.Win32;

namespace Drydock.Windows.Tests.Leftovers;

/// <summary>La lectura del registro, con una clave temporal en HKEY_CURRENT_USER que hace de «Software».</summary>
public sealed class LeftoverCandidateReaderRegistryTests : IDisposable
{
    private readonly string _keyPath = $@"Software\Drydock.Tests\{Guid.NewGuid():N}";

    public void Dispose() => Registry.CurrentUser.DeleteSubKeyTree(_keyPath, throwOnMissingSubKey: false);

    [Fact]
    public async Task Reads_first_and_second_level_keys()
    {
        Registry.CurrentUser.CreateSubKey($@"{_keyPath}\Acme\Acme Player")?.Dispose();
        Registry.CurrentUser.CreateSubKey($@"{_keyPath}\Acme\Acme Editor")?.Dispose();
        var temp = Path.GetTempPath();
        var reader = new LeftoverCandidateReader(
            new KnownFolders { Windows = temp, ProgramFiles = temp, ProgramData = temp, UserProfile = temp, AppDataRoaming = temp, AppDataLocal = temp },
            [new RegistryRoot(RegistryHive.CurrentUser, RegistryView.Default, _keyPath, @"HKCU\Prueba")]);
        var app = new InstalledApp { Id = "test:x", Name = "Acme Player", Source = AppSource.Registry, Scope = InstallScope.User };

        var candidates = (await reader.ReadAsync(app)).Where(candidate => candidate.Kind == LeftoverKind.RegistryKey).ToList();

        var acme = Assert.Single(candidates, candidate => candidate.Path == @"HKCU\Prueba\Acme");
        Assert.NotNull(acme.ChildNames);
        Assert.Equal(2, acme.ChildNames.Count);
        Assert.Contains(candidates, candidate => candidate.Path == @"HKCU\Prueba\Acme\Acme Player" && candidate.Name == "Acme Player");
    }
}
