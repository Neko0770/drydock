using Drydock.Core.Apps;
using Drydock.Core.Inventory;
using Drydock.Core.Tests.Fakes;

namespace Drydock.Core.Tests.Inventory;

public class AppInventoryTests
{
    [Fact]
    public void Merge_RemovesTheSameAppRegisteredTwice()
    {
        var apps = new[]
        {
            TestApps.Create("Example Tool", id: "registry:HKLM64:Tool", installLocation: @"C:\Tools\Example"),
            TestApps.Create("Example Tool", id: "registry:HKLM32:Tool", installLocation: @"C:\Tools\Example"),
        };

        var merged = AppInventory.Merge(apps);

        Assert.Single(merged);
    }

    [Fact]
    public void Merge_KeepsDifferentVersions()
    {
        var apps = new[]
        {
            TestApps.Create("Example Runtime", id: "a", version: "6.0"),
            TestApps.Create("Example Runtime", id: "b", version: "8.0"),
        };

        var merged = AppInventory.Merge(apps);

        Assert.Equal(2, merged.Count);
    }

    [Fact]
    public void Merge_KeepsMachineAndUserInstallsInDifferentFolders()
    {
        var apps = new[]
        {
            TestApps.Create("Example Editor", id: "registry:HKLM64:Editor", installLocation: @"C:\Program Files\Editor", scope: InstallScope.Machine),
            TestApps.Create("Example Editor", id: "registry:HKCU:Editor", installLocation: @"C:\Users\Someone\AppData\Local\Editor", scope: InstallScope.User),
        };

        var merged = AppInventory.Merge(apps);

        Assert.Equal(2, merged.Count);
    }

    [Fact]
    public void Merge_PrefersTheEntryThatWindowsShows()
    {
        var apps = new[]
        {
            TestApps.Create("Example Suite", id: "hidden", isSystemComponent: true),
            TestApps.Create("Example Suite", id: "visible"),
        };

        var merged = AppInventory.Merge(apps);

        var app = Assert.Single(merged);
        Assert.Equal("visible", app.Id);
    }

    [Fact]
    public void Merge_PrefersTheMostCompleteEntry()
    {
        var apps = new[]
        {
            TestApps.Create("Example Game", id: "without-size"),
            TestApps.Create("Example Game", id: "with-size", estimatedSizeBytes: 1_024),
        };

        var merged = AppInventory.Merge(apps);

        var app = Assert.Single(merged);
        Assert.Equal("with-size", app.Id);
    }

    [Fact]
    public void Merge_CollapsesEntriesWithTheSameId()
    {
        var apps = new[]
        {
            TestApps.Create("Example", id: "same", version: "1.0"),
            TestApps.Create("Example", id: "same", version: "2.0"),
        };

        var merged = AppInventory.Merge(apps);

        Assert.Single(merged);
    }

    [Fact]
    public void Merge_NeverMixesDifferentSources()
    {
        var apps = new[]
        {
            TestApps.Create("Example Notes", id: "registry:x", source: AppSource.Registry),
            TestApps.Create("Example Notes", id: "msix:x", source: AppSource.Msix, scope: InstallScope.User),
        };

        var merged = AppInventory.Merge(apps);

        Assert.Equal(2, merged.Count);
    }

    [Fact]
    public void Merge_SortsByNameIgnoringCaseAndAccents()
    {
        var apps = new[]
        {
            TestApps.Create("zeta"),
            TestApps.Create("Árbol"),
            TestApps.Create("beta"),
        };

        var merged = AppInventory.Merge(apps);

        Assert.Equal(new[] { "Árbol", "beta", "zeta" }, merged.Select(app => app.Name));
    }
}
