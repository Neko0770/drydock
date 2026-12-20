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
    private readonly SafePointService _service;

    public SafePointServiceTests()
    {
        _links.SetApps([Acme]);
        _service = new SafePointService(new FakeCandidateSource(Config), _files, _downloader, _history, _links, new ManualTimeProvider());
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
}
