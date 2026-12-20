using Drydock.Core.Apps;
using Drydock.Core.Inventory;

namespace Drydock.Core.Tests.Inventory;

public class MsixPackageParserTests
{
    [Fact]
    public void Parse_MapsAllFieldsOfATypicalPackage()
    {
        var app = MsixPackageParser.Parse(Package() with
        {
            DisplayName = "Example Notes",
            PublisherDisplayName = "Example Corp",
            Version = "1.2.3.0",
            InstalledPath = @"C:\Program Files\WindowsApps\Example.Notes_1.2.3.0_x64__abc",
            InstalledDate = new DateTimeOffset(2025, 2, 10, 18, 30, 0, TimeSpan.FromHours(1)),
            Architecture = AppArchitecture.X64,
        });

        Assert.NotNull(app);
        Assert.Equal("msix:Example.Notes_abc", app.Id);
        Assert.Equal("Example Notes", app.Name);
        Assert.Equal("Example Corp", app.Publisher);
        Assert.Equal("1.2.3.0", app.Version);
        Assert.Equal(@"C:\Program Files\WindowsApps\Example.Notes_1.2.3.0_x64__abc", app.InstallLocation);
        Assert.Equal(new DateOnly(2025, 2, 10), app.InstallDate);
        Assert.Equal(AppSource.Msix, app.Source);
        Assert.Equal(InstallScope.User, app.Scope);
        Assert.Equal(AppArchitecture.X64, app.Architecture);
        Assert.Equal("Example.Notes_1.2.3.0_x64__abc", app.PackageFullName);
        Assert.Equal("Example.Notes_abc!App", app.AppUserModelId);
        Assert.False(app.IsSystemComponent);
        Assert.False(app.NoRemove);
    }

    [Fact]
    public void Parse_SkipsFrameworks()
    {
        Assert.Null(MsixPackageParser.Parse(Package() with { IsFramework = true }));
    }

    [Fact]
    public void Parse_SkipsResourcePackages()
    {
        Assert.Null(MsixPackageParser.Parse(Package() with { IsResourcePackage = true }));
    }

    [Fact]
    public void Parse_SkipsPackagesWithNothingToOpen()
    {
        Assert.Null(MsixPackageParser.Parse(Package() with { AppEntries = [] }));
    }

    [Fact]
    public void Parse_UsesTheAppEntryName_WhenThePackageNameIsAnUnresolvedResource()
    {
        var app = MsixPackageParser.Parse(Package() with
        {
            DisplayName = "ms-resource:AppName",
            AppEntries = [new MsixAppEntry("Example.Notes_abc!App", "Notes")],
        });

        Assert.NotNull(app);
        Assert.Equal("Notes", app.Name);
    }

    [Fact]
    public void Parse_FallsBackToTheIdentityName_WhenThereIsNoReadableName()
    {
        var app = MsixPackageParser.Parse(Package() with
        {
            DisplayName = "ms-resource:AppName",
            AppEntries = [new MsixAppEntry("Example.Notes_abc!App", null)],
        });

        Assert.NotNull(app);
        Assert.Equal("Example.Notes", app.Name);
    }

    [Fact]
    public void Parse_MarksSystemAppsAsHiddenAndNotRemovable()
    {
        var app = MsixPackageParser.Parse(Package() with { IsSystem = true });

        Assert.NotNull(app);
        Assert.True(app.IsSystemComponent);
        Assert.True(app.NoRemove);
    }

    [Fact]
    public void Parse_IgnoresInstallDatesThatMakeNoSense()
    {
        var app = MsixPackageParser.Parse(Package() with { InstalledDate = new DateTimeOffset(1601, 1, 1, 0, 0, 0, TimeSpan.Zero) });

        Assert.NotNull(app);
        Assert.Null(app.InstallDate);
    }

    private static MsixPackageInfo Package() => new()
    {
        FullName = "Example.Notes_1.2.3.0_x64__abc",
        FamilyName = "Example.Notes_abc",
        IdentityName = "Example.Notes",
        AppEntries = [new MsixAppEntry("Example.Notes_abc!App", "Example Notes")],
    };
}
