using Drydock.Core.Leftovers;
using Drydock.Core.Quarantine;
using Drydock.Windows.Quarantine;

namespace Drydock.Windows.Tests.Quarantine;

/// <summary>Mover, restaurar y borrar con carpetas temporales que hacen de AppData y de la cuarentena.</summary>
public sealed class LocalQuarantineOperationsTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "drydock-lq-" + Guid.NewGuid().ToString("N"));
    private readonly string _profile;
    private readonly string _store;
    private readonly LocalQuarantineOperations _operations;

    public LocalQuarantineOperationsTests()
    {
        _profile = Path.Combine(_root, "Ana");
        _store = Path.Combine(_root, "Ana", "Quarantine");
        Directory.CreateDirectory(_profile);
        var folders = new KnownFolders
        {
            Windows = Path.Combine(_root, "Windows"),
            ProgramFiles = Path.Combine(_root, "ProgramFiles"),
            ProgramData = Path.Combine(_root, "ProgramData"),
            UserProfile = _profile,
            AppDataRoaming = Path.Combine(_profile, "Roaming"),
            AppDataLocal = Path.Combine(_profile, "Local"),
        };
        _operations = new LocalQuarantineOperations(_store, folders);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static bool OnWindows => OperatingSystem.IsWindows();

    [Fact]
    public async Task Moves_a_folder_to_the_quarantine_restores_it_and_purges_it()
    {
        if (!OnWindows)
        {
            return; // Las reglas de rutas son de Windows (C:\…): en otros sistemas no aplica
        }

        var original = Path.Combine(_profile, "Roaming", "Acme");
        Directory.CreateDirectory(original);
        File.WriteAllText(Path.Combine(original, "config.ini"), "x");
        var stored = Path.Combine(_store, "entrada", "0");

        var moved = await _operations.ExecuteAsync([new QuarantineOperation(QuarantineAction.Quarantine, LeftoverKind.Folder, original, stored)]);
        Assert.True(moved[0].Succeeded, moved[0].Error);
        Assert.False(Directory.Exists(original));
        Assert.True(File.Exists(Path.Combine(stored, "config.ini")));

        var restored = await _operations.ExecuteAsync([new QuarantineOperation(QuarantineAction.Restore, LeftoverKind.Folder, original, stored)]);
        Assert.True(restored[0].Succeeded, restored[0].Error);
        Assert.True(File.Exists(Path.Combine(original, "config.ini")));

        await _operations.ExecuteAsync([new QuarantineOperation(QuarantineAction.Quarantine, LeftoverKind.Folder, original, stored)]);
        var purged = await _operations.ExecuteAsync([new QuarantineOperation(QuarantineAction.Purge, LeftoverKind.Folder, original, stored)]);
        Assert.True(purged[0].Succeeded, purged[0].Error);
        Assert.False(Directory.Exists(Path.Combine(_store, "entrada")));
    }

    [Fact]
    public async Task Refuses_to_store_outside_the_quarantine_and_to_overwrite_on_restore()
    {
        if (!OnWindows)
        {
            return;
        }

        var original = Path.Combine(_profile, "Roaming", "Acme");
        Directory.CreateDirectory(original);

        var outside = await _operations.ExecuteAsync([new QuarantineOperation(QuarantineAction.Quarantine, LeftoverKind.Folder, original, Path.Combine(_root, "fuera"))]);
        var overwrite = await _operations.ExecuteAsync([new QuarantineOperation(QuarantineAction.Restore, LeftoverKind.Folder, original, Path.Combine(_store, "e", "0"))]);

        Assert.False(outside[0].Succeeded);
        Assert.True(Directory.Exists(original));
        Assert.False(overwrite[0].Succeeded);
    }
}
