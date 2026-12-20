using Drydock.Core.Leftovers;
using Drydock.Core.SafePoints;
using Drydock.Windows.SafePoints;

namespace Drydock.Windows.Tests.SafePoints;

/// <summary>Copiar y devolver con carpetas temporales que hacen de AppData y de los puntos seguros.</summary>
public sealed class SafePointFilesTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "drydock-sp-" + Guid.NewGuid().ToString("N"));
    private readonly string _appData;
    private readonly SafePointFiles _files;

    public SafePointFilesTests()
    {
        var profile = Path.Combine(_root, "Ana");
        _appData = Path.Combine(profile, "Roaming");
        Directory.CreateDirectory(_appData);
        var folders = new KnownFolders
        {
            Windows = Path.Combine(_root, "Windows"),
            ProgramFiles = Path.Combine(_root, "ProgramFiles"),
            ProgramData = Path.Combine(_root, "ProgramData"),
            UserProfile = profile,
            AppDataRoaming = _appData,
            AppDataLocal = Path.Combine(profile, "Local"),
        };
        _files = new SafePointFiles(Path.Combine(profile, "Local", "Drydock", "SafePoints"), folders);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public async Task Copies_a_folder_without_touching_it_and_puts_it_back()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var config = Path.Combine(_appData, "Acme");
        Directory.CreateDirectory(Path.Combine(config, "perfiles"));
        await File.WriteAllTextAsync(Path.Combine(config, "perfiles", "ajustes.ini"), "tema=oscuro");
        var id = Guid.NewGuid();

        var items = await _files.CopyAsync(id, [new PlannedCopy(SafePointItemKind.Folder, config)]);

        Assert.Single(items);
        Assert.True(File.Exists(Path.Combine(config, "perfiles", "ajustes.ini"))); // El original sigue ahí

        // La app «nueva» deja su configuración por defecto; deshacer pone la antigua encima
        await File.WriteAllTextAsync(Path.Combine(config, "perfiles", "ajustes.ini"), "tema=claro");
        var results = await _files.RestoreAsync(items);

        Assert.All(results, result => Assert.True(result.Succeeded, result.Error));
        Assert.Equal("tema=oscuro", await File.ReadAllTextAsync(Path.Combine(config, "perfiles", "ajustes.ini")));
        Assert.True(await _files.TotalBytesAsync() > 0);

        await _files.DeleteAsync(id);
        Assert.False(Directory.Exists(_files.FolderFor(id)));
    }

    [Fact]
    public async Task Does_not_put_back_a_copy_from_outside_its_folder()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var item = new SafePointItem(SafePointItemKind.Folder, Path.Combine(_appData, "Acme"), Path.Combine(_root, "otra-cosa"), RequiresAdmin: false);

        var results = await _files.RestoreAsync([item]);

        Assert.False(Assert.Single(results).Succeeded);
    }
}
