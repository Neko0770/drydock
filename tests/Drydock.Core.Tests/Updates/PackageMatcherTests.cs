using Drydock.Core.Apps;
using Drydock.Core.Tests.Fakes;
using Drydock.Core.Updates;

namespace Drydock.Core.Tests.Updates;

public class PackageMatcherTests
{
    private static WinGetPackageInfo Package(string name, string? publisher = null, string[]? productCodes = null, string[]? families = null) => new()
    {
        Id = "Test." + name.Replace(" ", string.Empty, StringComparison.Ordinal),
        Name = name,
        Publisher = publisher,
        CatalogName = "winget",
        ProductCodes = productCodes ?? [],
        PackageFamilyNames = families ?? [],
    };

    [Fact]
    public void Matches_registry_app_by_key_name()
    {
        var app = TestApps.Create("Firefox", id: "registry:HKLM64:Mozilla Firefox 120.0 (x64 es-ES)");
        var matcher = new PackageMatcher([app, TestApps.Create("Otra")]);

        var (found, kind) = matcher.Find(Package("Mozilla Firefox", productCodes: ["mozilla firefox 120.0 (x64 es-es)"]));

        Assert.Same(app, found);
        Assert.Equal(PackageMatchKind.Exact, kind);
    }

    [Fact]
    public void Matches_msi_app_by_product_code()
    {
        var app = TestApps.Create("7-Zip", id: "registry:HKLM32:Algo") with { WindowsInstallerProductCode = "{23170F69-40C1-2702-2301-000001000000}" };
        var matcher = new PackageMatcher([app]);

        var (found, kind) = matcher.Find(Package("7-Zip", productCodes: ["{23170F69-40C1-2702-2301-000001000000}"]));

        Assert.Same(app, found);
        Assert.Equal(PackageMatchKind.Exact, kind);
    }

    [Fact]
    public void Matches_msix_app_by_family_name()
    {
        var app = TestApps.Create("Terminal", id: "msix:Microsoft.WindowsTerminal_8wekyb3d8bbwe", source: AppSource.Msix);
        var matcher = new PackageMatcher([app]);

        var (found, kind) = matcher.Find(Package("Windows Terminal", families: ["Microsoft.WindowsTerminal_8wekyb3d8bbwe"]));

        Assert.Same(app, found);
        Assert.Equal(PackageMatchKind.Exact, kind);
    }

    [Fact]
    public void Falls_back_to_name_and_publisher_ignoring_case_and_accents()
    {
        var app = TestApps.Create("Café Player", publisher: "Ácme");
        var matcher = new PackageMatcher([app]);

        var (found, kind) = matcher.Find(Package("cafe player", publisher: "ACME"));

        Assert.Same(app, found);
        Assert.Equal(PackageMatchKind.NameAndPublisher, kind);
    }

    [Fact]
    public void Does_not_match_when_publisher_differs()
    {
        var matcher = new PackageMatcher([TestApps.Create("Player", publisher: "Acme")]);

        var (found, kind) = matcher.Find(Package("Player", publisher: "Other Corp"));

        Assert.Null(found);
        Assert.Equal(PackageMatchKind.None, kind);
    }

    [Fact]
    public void Does_not_match_when_the_name_is_ambiguous()
    {
        var matcher = new PackageMatcher(
        [
            TestApps.Create("Player", id: "test:a", publisher: null),
            TestApps.Create("Player", id: "test:b", publisher: null),
        ]);

        var (found, kind) = matcher.Find(Package("Player"));

        Assert.Null(found);
        Assert.Equal(PackageMatchKind.None, kind);
    }

    [Fact]
    public void Exact_match_wins_over_name()
    {
        var byName = TestApps.Create("Tool", id: "test:tool");
        var byKey = TestApps.Create("Tool (x64)", id: "registry:HKCU:ToolKey");
        var matcher = new PackageMatcher([byName, byKey]);

        var (found, _) = matcher.Find(Package("Tool", productCodes: ["ToolKey"]));

        Assert.Same(byKey, found);
    }

    [Fact]
    public void Returns_none_when_nothing_fits()
    {
        var matcher = new PackageMatcher([TestApps.Create("Algo")]);

        Assert.Equal(PackageMatchKind.None, matcher.Find(Package("Nada")).Kind);
    }
}
