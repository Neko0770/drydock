using Drydock.Core.Leftovers;
using Drydock.Core.Quarantine;
using Drydock.Core.Tests.Fakes;

namespace Drydock.Core.Tests.Quarantine;

public class QuarantineServiceTests
{
    private static readonly QuarantineRoots Roots = new(@"C:\Users\Ana\AppData\Local\Drydock\Quarantine", @"C:\ProgramData\Drydock\Quarantine");

    private readonly FakeQuarantineOperations _local = new();
    private readonly FakeQuarantineOperations _elevated = new();
    private readonly FakeQuarantineStore _store = new();
    private readonly ManualTimeProvider _clock = new();

    private QuarantineService CreateService() => new(_local, _elevated, _store, Roots, QuarantineRulesTests.Folders, _clock);

    private static readonly Leftover UserFolder = new(LeftoverKind.Folder, @"C:\Users\Ana\AppData\Roaming\App", LeftoverConfidence.Medium, LeftoverReason.NamedAfterApp);
    private static readonly Leftover MachineFolder = new(LeftoverKind.Folder, @"C:\Program Files\App", LeftoverConfidence.High, LeftoverReason.InstallFolderStillExists);
    private static readonly Leftover MachineKey = new(LeftoverKind.RegistryKey, @"HKLM\SOFTWARE\App", LeftoverConfidence.Medium, LeftoverReason.NamedAfterApp);

    [Fact]
    public async Task User_items_are_moved_in_the_app_and_admin_items_in_one_elevated_batch()
    {
        var outcome = await CreateService().QuarantineAsync("App", [UserFolder, MachineFolder, MachineKey], simulate: false);

        Assert.Equal(UserFolder.Path, Assert.Single(_local.Received).OriginalPath);
        Assert.Equal(2, _elevated.Received.Count);
        Assert.All(_elevated.Received, operation => Assert.StartsWith(Roots.Machine, operation.StoredPath, StringComparison.Ordinal));
        Assert.StartsWith(Roots.User, _local.Received[0].StoredPath, StringComparison.Ordinal);
        Assert.Equal(3, outcome.Succeeded);
        Assert.Equal(2, outcome.NeedingAdmin);

        var entry = Assert.Single(_store.Entries);
        Assert.Equal("App", entry.AppName);
        Assert.Equal(3, entry.Items.Count);
    }

    [Fact]
    public async Task Simulation_touches_nothing()
    {
        var outcome = await CreateService().QuarantineAsync("App", [UserFolder, MachineFolder], simulate: true);

        Assert.True(outcome.Simulated);
        Assert.Equal(2, outcome.Succeeded);
        Assert.Equal(1, outcome.NeedingAdmin);
        Assert.Empty(_local.Received);
        Assert.Empty(_elevated.Received);
        Assert.Empty(_store.Entries);
    }

    [Fact]
    public async Task Only_what_was_really_moved_is_kept_in_the_list()
    {
        _elevated.CancelAll = true; // El usuario dice «No» al UAC

        var outcome = await CreateService().QuarantineAsync("App", [UserFolder, MachineFolder], simulate: false);

        Assert.True(outcome.AdminCancelled);
        Assert.Equal(UserFolder.Path, Assert.Single(Assert.Single(_store.Entries).Items).OriginalPath);
    }

    [Fact]
    public async Task Protected_leftovers_are_never_sent()
    {
        var windows = new Leftover(LeftoverKind.Folder, @"C:\Windows\System32", LeftoverConfidence.High, LeftoverReason.NamedAfterApp);

        await CreateService().QuarantineAsync("App", [windows], simulate: false);

        Assert.Empty(_local.Received);
        Assert.Empty(_elevated.Received);
    }

    [Fact]
    public async Task Restore_brings_everything_back_and_keeps_what_failed()
    {
        var service = CreateService();
        await service.QuarantineAsync("App", [UserFolder, MachineFolder], simulate: false);
        var entry = _store.Entries[0];
        _local.FailPaths.Add(UserFolder.Path);

        var outcome = await service.RestoreAsync(entry.Id);

        Assert.Equal(1, outcome.Succeeded);
        Assert.Contains(_elevated.Received, operation => operation.Action == QuarantineAction.Restore);
        Assert.Equal(UserFolder.Path, Assert.Single(Assert.Single(_store.Entries).Items).OriginalPath);
    }

    [Fact]
    public async Task Purge_expired_deletes_old_user_entries_only()
    {
        var service = CreateService();
        await service.QuarantineAsync("Vieja", [UserFolder], simulate: false);
        await service.QuarantineAsync("Admin", [MachineFolder], simulate: false);
        _clock.Advance(TimeSpan.FromDays(8));
        await service.QuarantineAsync("Nueva", [UserFolder with { Path = @"C:\Users\Ana\AppData\Local\Otra" }], simulate: false);

        var purged = await service.PurgeExpiredAsync(7);

        Assert.Equal(1, purged);
        Assert.Equal(new[] { "Admin", "Nueva" }, _store.Entries.Select(entry => entry.AppName).ToList());
        Assert.Contains(_local.Received, operation => operation.Action == QuarantineAction.Purge);
    }
}
