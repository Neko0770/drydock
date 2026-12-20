using Drydock.Core.Apps;
using Drydock.Core.Leftovers;
using Drydock.Windows.Leftovers;

namespace Drydock.Windows.Tests.Leftovers;

/// <summary>La lectura de carpetas, con carpetas temporales que hacen de Program Files, AppData…</summary>
public sealed class LeftoverCandidateReaderTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "drydock-leftovers-" + Guid.NewGuid().ToString("N"));

    public LeftoverCandidateReaderTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Make(params string[] parts)
    {
        var path = Path.Combine([_root, .. parts]);
        Directory.CreateDirectory(path);
        return path;
    }

    private LeftoverCandidateReader CreateReader() => new(
        new KnownFolders
        {
            Windows = Path.Combine(_root, "Windows"),
            ProgramFiles = Make("ProgramFiles"),
            ProgramData = Make("ProgramData"),
            UserProfile = Make("Users", "Ana"),
            AppDataRoaming = Make("Users", "Ana", "Roaming"),
            AppDataLocal = Path.Combine(_root, "NoExiste"),
        },
        []);

    [Fact]
    public async Task Reads_the_install_folder_and_the_folders_of_each_place()
    {
        var install = Make("ProgramFiles", "Acme", "Player");
        Make("ProgramData", "Acme", "Licencias");
        Make("Users", "Ana", "Roaming", "Acme Player");
        File.WriteAllText(Path.Combine(Make("ProgramData", "Acme"), "config.ini"), "x");
        var app = new InstalledApp { Id = "test:player", Name = "Acme Player", Source = AppSource.Registry, Scope = InstallScope.Machine, InstallLocation = install };

        var candidates = await CreateReader().ReadAsync(app);

        Assert.Contains(candidates, candidate => candidate.Location == LeftoverLocation.InstallFolder && candidate.Path == install);
        var acmeData = Assert.Single(candidates, candidate => candidate.Location == LeftoverLocation.ProgramData && candidate.Name == "Acme");
        Assert.NotNull(acmeData.ChildNames);
        Assert.Equal(2, acmeData.ChildNames.Count);
        Assert.Contains("Licencias", acmeData.ChildNames);
        Assert.Contains("config.ini", acmeData.ChildNames);
        Assert.Contains(candidates, candidate => candidate.Name == "Licencias");                   // Segundo nivel
        Assert.Contains(candidates, candidate => candidate.Location == LeftoverLocation.AppDataRoaming && candidate.Name == "Acme Player");
        Assert.Contains(candidates, candidate => candidate.Location == LeftoverLocation.ProgramFiles && candidate.Name == "Player");
    }

    [Fact]
    public async Task Missing_places_and_apps_without_install_folder_do_not_fail()
    {
        var app = new InstalledApp { Id = "msix:Algo", Name = "Algo", Source = AppSource.Msix, Scope = InstallScope.User, InstallLocation = Path.Combine(_root, "NoEsta") };

        var candidates = await CreateReader().ReadAsync(app);

        Assert.DoesNotContain(candidates, candidate => candidate.Location is LeftoverLocation.InstallFolder or LeftoverLocation.UninstallEntry);
    }
}
