using Drydock.Core.Apps;
using Drydock.Core.Inventory;
using Drydock.Core.Tests.Fakes;

namespace Drydock.Core.Tests.Inventory;

public class AppQueryTests
{
    [Fact]
    public void Apply_SearchIgnoresCaseAndAccents()
    {
        var apps = new[] { TestApps.Create("Café Studio"), TestApps.Create("Bar Tool") };

        var result = AppQuery.Apply(apps, new AppFilter { SearchText = "CAFE" });

        var app = Assert.Single(result);
        Assert.Equal("Café Studio", app.Name);
    }

    [Fact]
    public void Apply_SearchNeedsEveryWord()
    {
        var apps = new[]
        {
            TestApps.Create("Microsoft Visual C++ 2022"),
            TestApps.Create("Microsoft Edge"),
            TestApps.Create("Visual Studio Code"),
        };

        var result = AppQuery.Apply(apps, new AppFilter { SearchText = "micro visual" });

        var app = Assert.Single(result);
        Assert.Equal("Microsoft Visual C++ 2022", app.Name);
    }

    [Fact]
    public void Apply_SearchAlsoLooksAtThePublisher()
    {
        var apps = new[] { TestApps.Create("Archiver", publisher: "Igor Pavlov"), TestApps.Create("Editor") };

        var result = AppQuery.Apply(apps, new AppFilter { SearchText = "pavlov" });

        var app = Assert.Single(result);
        Assert.Equal("Archiver", app.Name);
    }

    [Fact]
    public void Apply_HidesSystemComponentsByDefault()
    {
        var apps = new[] { TestApps.Create("Visible"), TestApps.Create("Hidden", isSystemComponent: true) };

        var result = AppQuery.Apply(apps, new AppFilter());

        var app = Assert.Single(result);
        Assert.Equal("Visible", app.Name);
    }

    [Fact]
    public void Apply_ShowsSystemComponents_WhenAsked()
    {
        var apps = new[] { TestApps.Create("Visible"), TestApps.Create("Hidden", isSystemComponent: true) };

        var result = AppQuery.Apply(apps, new AppFilter { IncludeSystemComponents = true });

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void Apply_FiltersBySource()
    {
        var apps = new[] { TestApps.Create("Classic"), TestApps.Create("Store App", source: AppSource.Msix) };

        var result = AppQuery.Apply(apps, new AppFilter { Source = AppSource.Msix });

        var app = Assert.Single(result);
        Assert.Equal("Store App", app.Name);
    }

    [Fact]
    public void Apply_FiltersByScope()
    {
        var apps = new[] { TestApps.Create("For Everyone"), TestApps.Create("Just Me", scope: InstallScope.User) };

        var result = AppQuery.Apply(apps, new AppFilter { Scope = InstallScope.User });

        var app = Assert.Single(result);
        Assert.Equal("Just Me", app.Name);
    }

    [Fact]
    public void Apply_SortsByNameDescending()
    {
        var apps = new[] { TestApps.Create("beta"), TestApps.Create("Alpha"), TestApps.Create("gamma") };

        var result = AppQuery.Apply(apps, new AppFilter { SortBy = AppSortField.Name, Descending = true });

        Assert.Equal(new[] { "gamma", "beta", "Alpha" }, result.Select(app => app.Name));
    }

    [Theory]
    [InlineData(false, new[] { "Small", "Big", "Unknown" })]
    [InlineData(true, new[] { "Big", "Small", "Unknown" })]
    public void Apply_SortsBySize_WithUnknownSizesLast(bool descending, string[] expected)
    {
        var apps = new[]
        {
            TestApps.Create("Unknown"),
            TestApps.Create("Big", estimatedSizeBytes: 5_000),
            TestApps.Create("Small", estimatedSizeBytes: 10),
        };

        var result = AppQuery.Apply(apps, new AppFilter { SortBy = AppSortField.Size, Descending = descending });

        Assert.Equal(expected, result.Select(app => app.Name));
    }

    [Fact]
    public void Apply_SortsBySize_UsingTheRealSizeWhenGiven()
    {
        var apps = new[]
        {
            TestApps.Create("Declares Little", estimatedSizeBytes: 10),
            TestApps.Create("Declares A Lot", estimatedSizeBytes: 5_000),
        };
        var realSizes = new Dictionary<string, long> { ["Declares Little"] = 9_000, ["Declares A Lot"] = 100 };

        var result = AppQuery.Apply(
            apps,
            new AppFilter { SortBy = AppSortField.Size, Descending = true },
            app => realSizes.TryGetValue(app.Name, out var size) ? size : null);

        Assert.Equal(new[] { "Declares Little", "Declares A Lot" }, result.Select(app => app.Name));
    }

    [Fact]
    public void Apply_SortsByInstallDateDescending_WithUnknownDatesLast()
    {
        var apps = new[]
        {
            TestApps.Create("No Date"),
            TestApps.Create("Old", installDate: new DateOnly(2020, 1, 1)),
            TestApps.Create("New", installDate: new DateOnly(2025, 6, 1)),
        };

        var result = AppQuery.Apply(apps, new AppFilter { SortBy = AppSortField.InstallDate, Descending = true });

        Assert.Equal(new[] { "New", "Old", "No Date" }, result.Select(app => app.Name));
    }

    [Fact]
    public void Apply_SortsByPublisher_WithMissingPublishersLast()
    {
        var apps = new[]
        {
            TestApps.Create("Nobody", publisher: null),
            TestApps.Create("From Zeta", publisher: "Zeta"),
            TestApps.Create("From Acme", publisher: "Acme"),
        };

        var result = AppQuery.Apply(apps, new AppFilter { SortBy = AppSortField.Publisher });

        Assert.Equal(new[] { "From Acme", "From Zeta", "Nobody" }, result.Select(app => app.Name));
    }
}
