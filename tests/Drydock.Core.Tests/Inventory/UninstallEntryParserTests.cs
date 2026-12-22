using Drydock.Core.Apps;
using Drydock.Core.Inventory;

namespace Drydock.Core.Tests.Inventory;

public class UninstallEntryParserTests
{
    [Fact]
    public void Parse_MapsAllFieldsOfATypicalEntry()
    {
        var app = UninstallEntryParser.Parse(Entry(
            ("DisplayName", "Example Editor"),
            ("DisplayVersion", "24.08"),
            ("Publisher", "Example Corp"),
            ("InstallLocation", @"C:\Program Files\Example Editor\"),
            ("InstallDate", "20240315"),
            ("EstimatedSize", 5_632),
            ("UninstallString", @"""C:\Program Files\Example Editor\uninstall.exe"""),
            ("QuietUninstallString", @"""C:\Program Files\Example Editor\uninstall.exe"" /S"),
            ("DisplayIcon", @"C:\Program Files\Example Editor\editor.exe,0")));

        Assert.NotNull(app);
        Assert.Equal("registry:HKLM64:TestApp", app.Id);
        Assert.Equal("Example Editor", app.Name);
        Assert.Equal("24.08", app.Version);
        Assert.Equal("Example Corp", app.Publisher);
        Assert.Equal(@"C:\Program Files\Example Editor", app.InstallLocation);
        Assert.Equal(new DateOnly(2024, 3, 15), app.InstallDate);
        Assert.Equal(5_632L * 1024, app.EstimatedSizeBytes);
        Assert.Equal(AppSource.Registry, app.Source);
        Assert.Equal(InstallScope.Machine, app.Scope);
        Assert.Equal(@"""C:\Program Files\Example Editor\uninstall.exe""", app.UninstallCommand);
        Assert.Equal(@"""C:\Program Files\Example Editor\uninstall.exe"" /S", app.QuietUninstallCommand);
        Assert.Equal(@"C:\Program Files\Example Editor\editor.exe,0", app.DisplayIcon);
        Assert.False(app.IsSystemComponent);
        Assert.False(app.NoRemove);
        Assert.Null(app.WindowsInstallerProductCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_ReturnsNull_WhenThereIsNoDisplayName(string? displayName)
    {
        var app = UninstallEntryParser.Parse(Entry(("DisplayName", displayName), ("DisplayVersion", "1.0")));

        Assert.Null(app);
    }

    [Theory]
    [InlineData("ParentKeyName")]
    [InlineData("ParentDisplayName")]
    public void Parse_ReturnsNull_ForUpdatesThatBelongToAnotherApp(string parentValueName)
    {
        var app = UninstallEntryParser.Parse(Entry(("DisplayName", "Update for Example"), (parentValueName, "Example")));

        Assert.Null(app);
    }

    [Theory]
    [InlineData("Update")]
    [InlineData("Hotfix")]
    [InlineData("Security Update")]
    [InlineData("service pack")]
    public void Parse_ReturnsNull_ForPatchReleaseTypes(string releaseType)
    {
        var app = UninstallEntryParser.Parse(Entry(("DisplayName", "Some patch"), ("ReleaseType", releaseType)));

        Assert.Null(app);
    }

    [Fact]
    public void Parse_ReturnsNull_ForWindowsUpdateKeys()
    {
        var app = UninstallEntryParser.Parse(Entry(RegistryLocation.MachineNative, "KB5034441", ("DisplayName", "Security Update for Windows")));

        Assert.Null(app);
    }

    [Fact]
    public void Parse_KeepsSystemComponents_ButMarksThem()
    {
        var app = UninstallEntryParser.Parse(Entry(("DisplayName", "Example Runtime"), ("SystemComponent", 1)));

        Assert.NotNull(app);
        Assert.True(app.IsSystemComponent);
    }

    [Fact]
    public void Parse_ReadsNoRemove()
    {
        var app = UninstallEntryParser.Parse(Entry(("DisplayName", "Locked App"), ("NoRemove", 1)));

        Assert.NotNull(app);
        Assert.True(app.NoRemove);
    }

    [Theory]
    [InlineData("20240315", 2024, 3, 15)]
    [InlineData("2024-03-15", 2024, 3, 15)]
    [InlineData("2024/03/15", 2024, 3, 15)]
    [InlineData("3/15/2024", 2024, 3, 15)]
    [InlineData(" 20231201 ", 2023, 12, 1)]
    public void Parse_UnderstandsTheUsualInstallDateFormats(string raw, int year, int month, int day)
    {
        var app = UninstallEntryParser.Parse(Entry(("DisplayName", "App"), ("InstallDate", raw)));

        Assert.NotNull(app);
        Assert.Equal(new DateOnly(year, month, day), app.InstallDate);
    }

    [Theory]
    [InlineData("not a date")]
    [InlineData("19000101")]
    [InlineData("20241345")]
    [InlineData("")]
    public void Parse_IgnoresInstallDatesThatMakeNoSense(string raw)
    {
        var app = UninstallEntryParser.Parse(Entry(("DisplayName", "App"), ("InstallDate", raw)));

        Assert.NotNull(app);
        Assert.Null(app.InstallDate);
    }

    [Fact]
    public void Parse_UnderstandsInstallDateAsUnixTimestamp()
    {
        // 1710460800 = 2024-03-15 00:00:00 UTC
        var app = UninstallEntryParser.Parse(Entry(("DisplayName", "App"), ("InstallDate", 1_710_460_800)));

        Assert.NotNull(app);
        Assert.Equal(new DateOnly(2024, 3, 15), app.InstallDate);
    }

    [Fact]
    public void Parse_IgnoresAnEstimatedSizeOfZero()
    {
        var app = UninstallEntryParser.Parse(Entry(("DisplayName", "App"), ("EstimatedSize", 0)));

        Assert.NotNull(app);
        Assert.Null(app.EstimatedSizeBytes);
    }

    [Fact]
    public void Parse_TreatsEstimatedSizeAsAnUnsignedDword()
    {
        // Un DWORD de 3 000 000 000 KB llega a .NET como int negativo
        var app = UninstallEntryParser.Parse(Entry(("DisplayName", "Huge App"), ("EstimatedSize", unchecked((int)3_000_000_000u))));

        Assert.NotNull(app);
        Assert.Equal(3_000_000_000L * 1024, app.EstimatedSizeBytes);
    }

    [Fact]
    public void Parse_BuildsTheVersionFromItsParts_WhenDisplayVersionIsMissing()
    {
        var app = UninstallEntryParser.Parse(Entry(("DisplayName", "Old App"), ("VersionMajor", 3), ("VersionMinor", 2)));

        Assert.NotNull(app);
        Assert.Equal("3.2", app.Version);
    }

    [Theory]
    [InlineData(@"""C:\Apps\Tool""", @"C:\Apps\Tool")]
    [InlineData(@"C:\Apps\Tool\", @"C:\Apps\Tool")]
    [InlineData(@"C:\", @"C:\")]
    [InlineData("  ", null)]
    public void Parse_CleansTheInstallLocation(string raw, string? expected)
    {
        var app = UninstallEntryParser.Parse(Entry(("DisplayName", "Tool"), ("InstallLocation", raw)));

        Assert.NotNull(app);
        Assert.Equal(expected, app.InstallLocation);
    }

    [Fact]
    public void Parse_TakesTheProductCode_FromWindowsInstallerEntries()
    {
        var app = UninstallEntryParser.Parse(Entry(
            RegistryLocation.MachineNative,
            "{23170f69-40c1-2702-2408-000001000000}",
            ("DisplayName", "MSI App"),
            ("WindowsInstaller", 1)));

        Assert.NotNull(app);
        Assert.Equal("{23170F69-40C1-2702-2408-000001000000}", app.WindowsInstallerProductCode);
    }

    [Fact]
    public void Parse_LeavesTheProductCodeEmpty_WhenTheKeyIsNotAGuid()
    {
        var app = UninstallEntryParser.Parse(Entry(RegistryLocation.MachineNative, "MsiApp", ("DisplayName", "MSI App"), ("WindowsInstaller", 1)));

        Assert.NotNull(app);
        Assert.Null(app.WindowsInstallerProductCode);
    }

    [Theory]
    [InlineData(RegistryLocation.MachineNative, InstallScope.Machine, AppArchitecture.Unknown, "registry:HKLM64:TestApp")]
    [InlineData(RegistryLocation.MachineWow6432, InstallScope.Machine, AppArchitecture.X86, "registry:HKLM32:TestApp")]
    [InlineData(RegistryLocation.CurrentUser, InstallScope.User, AppArchitecture.Unknown, "registry:HKCU:TestApp")]
    public void Parse_DerivesScopeArchitectureAndIdFromTheLocation(RegistryLocation location, InstallScope scope, AppArchitecture architecture, string id)
    {
        var app = UninstallEntryParser.Parse(Entry(location, "TestApp", ("DisplayName", "App")));

        Assert.NotNull(app);
        Assert.Equal(scope, app.Scope);
        Assert.Equal(architecture, app.Architecture);
        Assert.Equal(id, app.Id);
    }

    [Fact]
    public void Parse_IgnoresTheCaseOfValueNames()
    {
        var entry = new RawUninstallEntry
        {
            Location = RegistryLocation.MachineNative,
            KeyName = "TestApp",
            // Diccionario que sí distingue mayúsculas: el traductor tiene que encontrarlo igual
            Values = new Dictionary<string, object?>(StringComparer.Ordinal) { ["displayname"] = "Lower Case App" },
        };

        var app = UninstallEntryParser.Parse(entry);

        Assert.NotNull(app);
        Assert.Equal("Lower Case App", app.Name);
    }

    [Fact]
    public void Parse_ReadsTheWebPages()
    {
        var app = UninstallEntryParser.Parse(Entry(
            ("DisplayName", "Example Editor"),
            ("URLUpdateInfo", "https://example.com/download"),
            ("URLInfoAbout", "https://example.com"),
            ("HelpLink", "https://example.com/help")));

        Assert.NotNull(app);
        Assert.Equal("https://example.com/download", app.UpdateInfoUrl);
        Assert.Equal("https://example.com", app.AboutUrl);
        Assert.Equal("https://example.com/help", app.HelpUrl);
    }

    private static RawUninstallEntry Entry(params (string Name, object? Value)[] values) =>
        Entry(RegistryLocation.MachineNative, "TestApp", values);

    private static RawUninstallEntry Entry(RegistryLocation location, string keyName, params (string Name, object? Value)[] values) =>
        new()
        {
            Location = location,
            KeyName = keyName,
            Values = values.ToDictionary(v => v.Name, v => v.Value, StringComparer.OrdinalIgnoreCase),
        };
}
