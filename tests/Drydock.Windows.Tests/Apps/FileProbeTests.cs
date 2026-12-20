using Drydock.Windows.Apps;

namespace Drydock.Windows.Tests.Apps;

public sealed class FileProbeTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "Drydock.Tests", Guid.NewGuid().ToString("N"));

    public FileProbeTests()
    {
        Directory.CreateDirectory(Path.Combine(_folder, "sub"));
        File.WriteAllBytes(Path.Combine(_folder, "app.exe"), []);
        File.WriteAllBytes(Path.Combine(_folder, "readme.txt"), []);
        File.WriteAllBytes(Path.Combine(_folder, "sub", "other.exe"), []);
    }

    [Fact]
    public void GetExecutables_ListsOnlyTheExecutablesOfTheFolderItself()
    {
        var executables = new FileProbe().GetExecutables(_folder);

        var executable = Assert.Single(executables);
        Assert.Equal(Path.Combine(_folder, "app.exe"), executable);
    }

    [Fact]
    public void GetExecutables_ReturnsNothing_WhenTheFolderDoesNotExist()
    {
        Assert.Empty(new FileProbe().GetExecutables(Path.Combine(_folder, "missing")));
    }

    [Fact]
    public void FileExists_ChecksTheDisk()
    {
        var probe = new FileProbe();

        Assert.True(probe.FileExists(Path.Combine(_folder, "app.exe")));
        Assert.False(probe.FileExists(Path.Combine(_folder, "missing.exe")));
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);
}
