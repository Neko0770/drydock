using Drydock.Core.Settings;
using Drydock.Data.Settings;

namespace Drydock.Data.Tests.Settings;

/// <summary>Prueba el archivo de ajustes en una carpeta temporal que se borra al terminar.</summary>
public sealed class JsonSettingsStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "Drydock.Tests", Guid.NewGuid().ToString("N"));

    private string FilePath => Path.Combine(_folder, "nested", "settings.json");

    [Fact]
    public void Load_ReturnsTheDefaults_WhenThereIsNoFile()
    {
        var settings = new JsonSettingsStore(FilePath).Load();

        Assert.Null(settings.Language);
    }

    [Fact]
    public void Save_ThenLoad_GivesBackTheSameSettings_AndCreatesTheFolder()
    {
        var store = new JsonSettingsStore(FilePath);

        store.Save(new AppSettings { Language = "ca" });
        var loaded = store.Load();

        Assert.Equal("ca", loaded.Language);
        Assert.True(File.Exists(FilePath));
        Assert.False(File.Exists(FilePath + ".tmp"));
    }

    [Fact]
    public void Save_ReplacesThePreviousSettings()
    {
        var store = new JsonSettingsStore(FilePath);

        store.Save(new AppSettings { Language = "ca" });
        store.Save(new AppSettings { Language = "es" });

        Assert.Equal("es", store.Load().Language);
    }

    [Fact]
    public void Load_ReturnsTheDefaults_WhenTheFileIsBroken()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath) ?? _folder);
        File.WriteAllText(FilePath, "{ esto no es JSON");

        var settings = new JsonSettingsStore(FilePath).Load();

        Assert.Null(settings.Language);
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }
}
