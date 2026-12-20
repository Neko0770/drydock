using Drydock.Core.Actions;
using Drydock.Core.Apps;
using Drydock.Core.Tests.Fakes;

namespace Drydock.Core.Tests.Actions;

public class UninstallCommandBuilderTests
{
    [Fact]
    public void Build_UsesMsiexecWithTheProductCode_ForWindowsInstallerApps()
    {
        var app = TestApps.Create("MSI App") with { WindowsInstallerProductCode = "{23170F69-40C1-2702-2408-000001000000}" };

        var command = UninstallCommandBuilder.Build(app);

        Assert.Equal(new CommandLine("msiexec.exe", "/x {23170F69-40C1-2702-2408-000001000000}"), command);
    }

    [Theory]
    [InlineData("MsiExec.exe /I{23170f69-40c1-2702-2408-000001000000}")]
    [InlineData("MsiExec.exe /X{23170F69-40C1-2702-2408-000001000000}")]
    [InlineData(@"""C:\Windows\System32\msiexec.exe"" /i {23170F69-40C1-2702-2408-000001000000}")]
    public void Build_TurnsMsiexecModifyIntoRemove(string uninstallCommand)
    {
        var app = TestApps.Create("MSI App") with { UninstallCommand = uninstallCommand };

        var command = UninstallCommandBuilder.Build(app);

        Assert.Equal(new CommandLine("msiexec.exe", "/x {23170F69-40C1-2702-2408-000001000000}"), command);
    }

    [Fact]
    public void Build_SplitsTheOfficialUninstallCommand()
    {
        var app = TestApps.Create("Classic App") with { UninstallCommand = @"""C:\Program Files\App\unins000.exe""" };

        var command = UninstallCommandBuilder.Build(app);

        Assert.Equal(new CommandLine(@"C:\Program Files\App\unins000.exe", string.Empty), command);
    }

    [Fact]
    public void Build_ReturnsNull_WhenThereIsNoUninstallCommand()
    {
        Assert.Null(UninstallCommandBuilder.Build(TestApps.Create("No Uninstaller")));
    }

    [Fact]
    public void Build_ReturnsNull_ForMsixApps()
    {
        var app = TestApps.Create("Store App", source: AppSource.Msix) with { UninstallCommand = "something.exe" };

        Assert.Null(UninstallCommandBuilder.Build(app));
    }
}
