using Drydock.Core.SafePoints;
using Drydock.Core.Tests.Quarantine;

namespace Drydock.Core.Tests.SafePoints;

public class UndoRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    private static readonly SafePointItem Config =
        new(SafePointItemKind.Folder, @"C:\Users\Ana\AppData\Roaming\App", @"D:\Puntos\1\0", RequiresAdmin: false);

    private static readonly SafePointItem Installer =
        new(SafePointItemKind.Installer, "App-1.2.0.exe", @"D:\Puntos\1\instalador.exe", RequiresAdmin: false);

    private static SafePoint Point(string? version = "1.2.0", string? winGet = null, bool msix = false, params SafePointItem[] items) =>
        new(Guid.NewGuid(), "app", "App", version, winGet, msix, SafePointReason.Uninstall, Now, items);

    [Fact]
    public void Installer_and_configuration_can_be_undone_fully()
    {
        var result = UndoRules.Assess(Point(items: [Config, Installer]));

        Assert.Equal(UndoLevel.Full, result.Level);
        Assert.Empty(result.Limits);
    }

    [Fact]
    public void Without_the_installer_WinGet_has_to_download_it_again()
    {
        var result = UndoRules.Assess(Point(winGet: "Acme.App", items: [Config]));

        Assert.Equal(UndoLevel.Partial, result.Level);
        Assert.Equal(new[] { UndoLimit.InstallerNotSaved }, result.Limits);
    }

    [Fact]
    public void Without_installer_nor_WinGet_only_the_configuration_comes_back()
    {
        var result = UndoRules.Assess(Point(items: [Config]));

        Assert.Equal(UndoLevel.Partial, result.Level);
        Assert.Equal(new[] { UndoLimit.CannotReinstall }, result.Limits);
    }

    [Fact]
    public void Msix_packages_cannot_go_back_to_an_old_version()
    {
        var result = UndoRules.Assess(Point(msix: true, items: [Config, Installer]));

        Assert.Equal(UndoLevel.Partial, result.Level);
        Assert.Contains(UndoLimit.MsixNoOldVersions, result.Limits);
    }

    [Fact]
    public void Unknown_version_without_configuration_cannot_be_undone()
    {
        var result = UndoRules.Assess(Point(version: null, winGet: "Acme.App"));

        Assert.Equal(UndoLevel.None, result.Level);
        Assert.Equal(new[] { UndoLimit.NoConfigurationSaved, UndoLimit.UnknownVersion }, result.Limits);
    }

    [Fact]
    public void Only_the_installer_is_a_partial_undo()
    {
        var result = UndoRules.Assess(Point(items: [Installer]));

        Assert.Equal(UndoLevel.Partial, result.Level);
        Assert.Equal(new[] { UndoLimit.NoConfigurationSaved }, result.Limits);
    }

    [Fact]
    public void Machine_configuration_left_out_is_only_partial()
    {
        var result = UndoRules.Assess(Point(items: [Config, Installer]) with { SkippedMachineItems = 1 });

        Assert.Equal(UndoLevel.Partial, result.Level);
        Assert.Equal(new[] { UndoLimit.MachineConfigurationNotSaved }, result.Limits);
    }

    [Theory]
    [InlineData(6, 7, false)]
    [InlineData(7, 7, true)]
    [InlineData(400, null, false)]
    public void Safe_points_expire_like_the_quarantine(int ageDays, int? retention, bool expired)
    {
        var point = Point(items: [Config]) with { CreatedAt = Now.AddDays(-ageDays) };

        Assert.Equal(expired, UndoRules.IsExpired(point, Now, retention));
    }

    [Theory]
    [InlineData(@"C:\Users\Ana\AppData\Roaming\App", @"C:\Users\Ana\AppData\Local\Drydock\SafePoints\1\0", true)]
    [InlineData(@"C:\ProgramData\App", @"C:\Users\Ana\AppData\Local\Drydock\SafePoints\1\0", false)]
    [InlineData(@"C:\Windows\System32", @"C:\Users\Ana\AppData\Local\Drydock\SafePoints\1\0", false)]
    [InlineData(@"C:\Users\Ana\AppData\Roaming\App", @"C:\Users\Ana\Downloads\otra-cosa", false)]
    public void Only_user_things_from_the_store_can_be_put_back(string original, string stored, bool allowed)
    {
        var item = new SafePointItem(SafePointItemKind.Folder, original, stored, RequiresAdmin: false);

        var reason = UndoRules.ValidateRestore(item, @"C:\Users\Ana\AppData\Local\Drydock\SafePoints", QuarantineRulesTests.Folders);

        Assert.Equal(allowed, reason is null);
    }
}
