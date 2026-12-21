using Drydock.Core.Apps;
using Drydock.Core.Leftovers;
using Drydock.Core.SafePoints;
using Drydock.Core.Tests.Fakes;
using Drydock.Core.Updates;

namespace Drydock.Core.Tests.SafePoints;

public class SafePointServiceTests
{
    private static readonly InstalledApp Acme = TestApps.Create("Acme Player", id: "acme", version: "1.2.0", publisher: "Acme");

    private static readonly LeftoverCandidate Config =
        new(LeftoverKind.Folder, @"C:\Users\Ana\AppData\Roaming\Acme Player", "Acme Player", LeftoverLocation.AppDataRoaming);

    private readonly FakeSafePointFiles _files = new();
    private readonly InMemoryHistoryStore _history = new();
    private readonly FakeDownloader _downloader = new();
    private readonly SafePointLinks _links = new();
    private readonly FakeReinstaller _reinstaller = new();
    private readonly ManualTimeProvider _clock = new();
    private readonly SafePointService _service;

    public SafePointServiceTests()
    {
        _links.SetApps([Acme]);
        _service = new SafePointService(new FakeCandidateSource(Config), _files, _downloader, _history, _links, _reinstaller, _clock);
    }

    private void LinkToWinGet(string? installedVersion = "1.2.0") => _links.SetUpdates([new PackageUpdate
    {
        PackageId = "Acme.Player",
        CatalogName = "winget",
        Name = "Acme Player",
        InstalledVersion = installedVersion,
        AvailableVersion = "1.3.0",
        AppId = "acme",
    }]);

    [Fact]
    public async Task Copies_the_configuration_and_downloads_the_installer_of_WinGet_apps()
    {
        LinkToWinGet();

        var point = await _service.CreateAsync(Acme, SafePointReason.Uninstall);

        Assert.NotNull(point);
        Assert.Equal("Acme.Player", point.WinGetPackageId);
        Assert.Contains(point.Items, item => item.Kind == SafePointItemKind.Folder);
        Assert.Contains(point.Items, item => item.Kind == SafePointItemKind.Installer);
        Assert.Equal(("Acme.Player", "1.2.0"), Assert.Single(_downloader.Calls));
        Assert.Equal(UndoLevel.Full, UndoRules.Assess(point).Level);
    }

    [Fact]
    public async Task Apps_without_WinGet_only_keep_their_configuration()
    {
        var point = await _service.CreateAsync(Acme, SafePointReason.Uninstall);

        Assert.NotNull(point);
        Assert.Empty(_downloader.Calls);
        Assert.Equal(UndoLevel.Partial, UndoRules.Assess(point).Level);
    }

    [Fact]
    public async Task The_uninstaller_records_the_action_with_its_safe_point()
    {
        var uninstaller = new SafePointUninstaller(new FakeUninstaller(UninstallOutcome.Completed), _service);

        await uninstaller.UninstallAsync(Acme);

        var entry = Assert.Single(_history.Entries);
        Assert.Equal(HistoryAction.Uninstall, entry.Action);
        Assert.Equal(HistoryOutcome.Completed, entry.Outcome);
        Assert.NotNull(entry.SafePoint);
    }

    [Fact]
    public async Task A_cancelled_uninstall_throws_its_safe_point_away()
    {
        var uninstaller = new SafePointUninstaller(new FakeUninstaller(UninstallOutcome.Cancelled), _service);

        await uninstaller.UninstallAsync(Acme);

        var entry = Assert.Single(_history.Entries);
        Assert.Null(entry.SafePoint);
        Assert.Single(_files.Deleted);
    }

    [Fact]
    public async Task The_updater_saves_a_safe_point_for_the_app_of_the_package()
    {
        LinkToWinGet();
        var updater = new SafePointUpdater(new FakePackageUpdater { Immediate = new UpdateResult(UpdateOutcome.Completed) }, _service);

        await updater.UpdateAsync(new UpdateRequest("Acme.Player", "winget", "1.3.0"), progress: null);

        var entry = Assert.Single(_history.Entries);
        Assert.Equal(HistoryAction.Update, entry.Action);
        Assert.Equal("Acme Player", entry.AppName);
        Assert.Equal(("1.2.0", "1.3.0"), (entry.FromVersion, entry.ToVersion));
        Assert.Equal(SafePointReason.Update, entry.SafePoint?.Reason);
    }

    [Fact]
    public async Task Undoing_an_uninstall_reinstalls_and_puts_the_configuration_back()
    {
        LinkToWinGet();
        await new SafePointUninstaller(new FakeUninstaller(UninstallOutcome.Completed), _service).UninstallAsync(Acme);
        var uninstall = Assert.Single(_history.Entries);

        var result = await _service.UndoAsync(uninstall.Id, retentionDays: 7);

        Assert.Equal(HistoryOutcome.Completed, result.Outcome);
        Assert.Single(_reinstaller.Calls);
        Assert.Contains(_files.Restored, item => item.Kind == SafePointItemKind.Folder);
        Assert.Equal(2, _history.Entries.Count);
        Assert.True(_history.Entries.Single(entry => entry.Id == uninstall.Id).Undone);
        Assert.Contains(_history.Entries, entry => entry.Action == HistoryAction.Undo);
    }

    [Fact]
    public async Task Something_already_undone_cannot_be_undone_again()
    {
        await new SafePointUninstaller(new FakeUninstaller(UninstallOutcome.Completed), _service).UninstallAsync(Acme);
        var uninstall = Assert.Single(_history.Entries);
        await _service.UndoAsync(uninstall.Id, retentionDays: 7);

        var again = await _service.UndoAsync(uninstall.Id, retentionDays: 7);

        Assert.Equal(ReinstallOutcome.NotPossible, again.Reinstall);
        Assert.Equal(HistoryOutcome.Failed, again.Outcome);
    }

    [Fact]
    public async Task An_expired_safe_point_cannot_be_undone()
    {
        await new SafePointUninstaller(new FakeUninstaller(UninstallOutcome.Completed), _service).UninstallAsync(Acme);
        var uninstall = Assert.Single(_history.Entries);
        _clock.Advance(TimeSpan.FromDays(8));

        Assert.False(UndoRules.CanUndo(uninstall, _clock.GetUtcNow(), retentionDays: 7));
        Assert.Equal(HistoryOutcome.Failed, (await _service.UndoAsync(uninstall.Id, retentionDays: 7)).Outcome);
    }

    [Fact]
    public async Task Expired_safe_points_are_deleted_but_the_history_stays()
    {
        await new SafePointUninstaller(new FakeUninstaller(UninstallOutcome.Completed), _service).UninstallAsync(Acme);
        _clock.Advance(TimeSpan.FromDays(3));
        Assert.Equal(0, await _service.PurgeExpiredAsync(retentionDays: 7));

        _clock.Advance(TimeSpan.FromDays(5));
        Assert.Equal(1, await _service.PurgeExpiredAsync(retentionDays: 7));

        var entry = Assert.Single(_history.Entries);
        Assert.Null(entry.SafePoint);
        Assert.Single(_files.Deleted);
    }

    [Fact]
    public async Task With_forever_nothing_expires()
    {
        await new SafePointUninstaller(new FakeUninstaller(UninstallOutcome.Completed), _service).UninstallAsync(Acme);
        _clock.Advance(TimeSpan.FromDays(400));

        Assert.Equal(0, await _service.PurgeExpiredAsync(retentionDays: null));
    }

    [Fact]
    public async Task Undoing_an_uninstall_that_cannot_reinstall_is_not_reported_as_done()
    {
        // Como 7-Zip sin paquete de WinGet: solo vuelve su configuración
        await new SafePointUninstaller(new FakeUninstaller(UninstallOutcome.Completed), _service).UninstallAsync(Acme);

        var result = await _service.UndoAsync(Assert.Single(_history.Entries).Id, retentionDays: 7);

        Assert.Empty(_reinstaller.Calls);
        Assert.False(result.Reinstalled);
        Assert.Equal(HistoryOutcome.Failed, result.Outcome);
        Assert.True(result.Restored > 0);
    }

    [Fact]
    public void Every_app_WinGet_knows_gets_its_package_not_only_those_with_updates()
    {
        _links.SetLinks([new PackageLink("acme", "Acme.Player", "1.2.0")]);

        Assert.Equal("Acme.Player", _links.PackageFor(Acme)?.PackageId);
        Assert.Equal("acme", _links.AppFor("acme.player")?.Id);
    }

    [Fact]
    public async Task The_same_installer_type_is_kept_to_install_it_again()
    {
        // 7-Zip tiene un .exe y un .msi: con el otro saldría como una app distinta
        var exe = new InstallerChoice("exe", "machine");
        _links.SetLinks([new PackageLink("acme", "Acme.Player", "1.2.0", exe)]);

        var point = await _service.CreateAsync(Acme, SafePointReason.Uninstall);

        Assert.Equal(exe, point?.Installer);
        Assert.Equal(exe, Assert.Single(_downloader.Installers));
    }
}
