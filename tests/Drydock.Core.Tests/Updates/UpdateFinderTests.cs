using Drydock.Core.Tests.Fakes;
using Drydock.Core.Updates;

namespace Drydock.Core.Tests.Updates;

public class UpdateFinderTests
{
    private static WinGetPackageInfo Package(string id, string? installed, string? available, bool updateAvailable = true, string? name = null) => new()
    {
        Id = id,
        Name = name ?? id,
        CatalogName = "winget",
        InstalledVersion = installed,
        AvailableVersion = available,
        IsUpdateAvailable = updateAvailable,
    };

    [Fact]
    public void Offers_packages_that_winget_says_have_an_update()
    {
        var updates = UpdateFinder.Find([], [Package("A.App", "1.0", "2.0"), Package("B.App", "3.0", "3.0", updateAvailable: false)], []);

        var update = Assert.Single(updates);
        Assert.Equal("A.App", update.PackageId);
        Assert.Equal("1.0", update.InstalledVersion);
        Assert.Equal("2.0", update.AvailableVersion);
        Assert.False(update.IsInstalledVersionUnknown);
    }

    [Theory]
    [InlineData("Unknown")]
    [InlineData("unknown")]
    [InlineData("")]
    [InlineData(null)]
    public void Shows_packages_with_unknown_installed_version(string? installed)
    {
        var update = Assert.Single(UpdateFinder.Find([], [Package("A.App", installed, "2.0", updateAvailable: false)], []));

        Assert.Null(update.InstalledVersion);
        Assert.True(update.IsInstalledVersionUnknown);
    }

    [Fact]
    public void Ignores_packages_without_available_version()
    {
        Assert.Empty(UpdateFinder.Find([], [Package("A.App", "1.0", null)], []));
    }

    [Fact]
    public void Never_update_rule_hides_the_package()
    {
        var rules = new[] { new UpdateRule("a.app", "A", UpdateRuleKind.NeverUpdate) };

        Assert.Empty(UpdateFinder.Find([], [Package("A.App", "1.0", "2.0")], rules));
    }

    [Fact]
    public void Skip_version_rule_hides_only_that_version()
    {
        var rules = new[] { new UpdateRule("A.App", "A", UpdateRuleKind.SkipVersion, "2.0") };

        Assert.Empty(UpdateFinder.Find([], [Package("A.App", "1.0", "2.0")], rules));
        Assert.Single(UpdateFinder.Find([], [Package("A.App", "1.0", "2.1")], rules));
    }

    [Fact]
    public void Uses_the_drydock_app_name_and_id_when_matched()
    {
        var app = TestApps.Create("Mi App Bonita", id: "registry:HKLM64:MiApp");
        var package = Package("Vendor.MiApp", "1.0", "2.0", name: "MiApp") with { ProductCodes = ["MiApp"] };

        var update = Assert.Single(UpdateFinder.Find([app], [package], []));

        Assert.Equal("Mi App Bonita", update.Name);
        Assert.Equal(app.Id, update.AppId);
        Assert.Equal(PackageMatchKind.Exact, update.MatchKind);
    }

    [Fact]
    public void Removes_duplicated_packages_and_sorts_by_name()
    {
        var updates = UpdateFinder.Find([], [Package("Z.App", "1", "2", name: "zeta"), Package("A.App", "1", "2", name: "Álfa"), Package("z.app", "1", "2", name: "zeta")], []);

        Assert.Equal(new[] { "A.App", "Z.App" }, updates.Select(update => update.PackageId).ToList());
    }
}
