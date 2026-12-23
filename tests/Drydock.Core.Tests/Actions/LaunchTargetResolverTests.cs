using Drydock.Core.Actions;
using Drydock.Core.Apps;
using Drydock.Core.Tests.Fakes;

namespace Drydock.Core.Tests.Actions;

public class LaunchTargetResolverTests
{
    [Fact]
    public void Resolve_OpensMsixAppsByTheirId()
    {
        var app = TestApps.Create("Store App", source: AppSource.Msix) with { AppUserModelId = "Example.Notes_abc!App" };

        var target = LaunchTargetResolver.Resolve(app, new FakeFileProbe());

        Assert.Equal(new LaunchTarget(LaunchTargetKind.AppUserModelId, "Example.Notes_abc!App"), target);
    }

    [Theory]
    [InlineData(@"C:\Apps\Editor\editor.exe,0")]
    [InlineData(@"""C:\Apps\Editor\editor.exe"",-101")]
    [InlineData(@"C:\Apps\Editor\editor.exe")]
    public void Resolve_UsesTheExecutableOfTheIcon(string displayIcon)
    {
        var app = TestApps.Create("Editor") with { DisplayIcon = displayIcon };

        var target = LaunchTargetResolver.Resolve(app, new FakeFileProbe(@"C:\Apps\Editor\editor.exe"));

        Assert.Equal(new LaunchTarget(LaunchTargetKind.Executable, @"C:\Apps\Editor\editor.exe"), target);
    }

    [Fact]
    public void Resolve_IgnoresAnIconThatPointsToTheUninstaller()
    {
        var app = TestApps.Create("Editor") with { DisplayIcon = @"C:\Apps\Editor\unins000.exe,0" };

        var target = LaunchTargetResolver.Resolve(app, new FakeFileProbe(@"C:\Apps\Editor\unins000.exe"));

        Assert.Null(target);
    }

    [Fact]
    public void Resolve_IgnoresAnIconFileThatDoesNotExist()
    {
        var app = TestApps.Create("Editor") with { DisplayIcon = @"C:\Old\editor.exe" };

        Assert.Null(LaunchTargetResolver.Resolve(app, new FakeFileProbe()));
    }

    [Fact]
    public void Resolve_UsesTheOnlyExecutableOfTheFolder_LeavingOutUninstallersAndUpdaters()
    {
        var app = TestApps.Create("Tool", installLocation: @"C:\Apps\Tool");
        var files = new FakeFileProbe(@"C:\Apps\Tool\tool.exe", @"C:\Apps\Tool\uninstall.exe", @"C:\Apps\Tool\updater.exe");

        var target = LaunchTargetResolver.Resolve(app, files);

        Assert.Equal(new LaunchTarget(LaunchTargetKind.Executable, @"C:\Apps\Tool\tool.exe"), target);
    }

    [Fact]
    public void Resolve_PicksTheExecutableThatLooksLikeTheAppName()
    {
        var app = TestApps.Create("Visual Studio Code", installLocation: @"C:\Apps\VSCode");
        var files = new FakeFileProbe(@"C:\Apps\VSCode\Code.exe", @"C:\Apps\VSCode\tunnel.exe");

        var target = LaunchTargetResolver.Resolve(app, files);

        Assert.Equal(new LaunchTarget(LaunchTargetKind.Executable, @"C:\Apps\VSCode\Code.exe"), target);
    }

    [Fact]
    public void Resolve_ReturnsNull_WhenItIsNotClear()
    {
        var app = TestApps.Create("Mystery Suite", installLocation: @"C:\Apps\Suite");
        var files = new FakeFileProbe(@"C:\Apps\Suite\alpha.exe", @"C:\Apps\Suite\beta.exe");

        Assert.Null(LaunchTargetResolver.Resolve(app, files));
    }

    [Fact]
    public void Resolve_ReturnsNull_WithoutIconOrFolder()
    {
        Assert.Null(LaunchTargetResolver.Resolve(TestApps.Create("Nothing"), new FakeFileProbe()));
    }

    [Fact]
    public void Resolve_UsesTheStartMenuShortcutWhenTheAppDoesNotSayWhereItIs()
    {
        var app = TestApps.Create("Adobe Creative Cloud");

        var target = LaunchTargetResolver.Resolve(app, new FakeFileProbe(
            @"C:\ProgramData\Microsoft\Windows\Start Menu\Programs\Adobe Creative Cloud.lnk",
            @"C:\ProgramData\Microsoft\Windows\Start Menu\Programs\Adobe\Uninstall Adobe Creative Cloud.lnk"));

        Assert.Equal(new LaunchTarget(LaunchTargetKind.Shortcut, @"C:\ProgramData\Microsoft\Windows\Start Menu\Programs\Adobe Creative Cloud.lnk"), target);
    }

    [Fact]
    public void Resolve_IgnoresShortcutsOfOtherApps()
    {
        var app = TestApps.Create("Adobe Creative Cloud");

        var target = LaunchTargetResolver.Resolve(app, new FakeFileProbe(@"C:\ProgramData\Microsoft\Windows\Start Menu\Programs\Blender.lnk"));

        Assert.Null(target);
    }
}
