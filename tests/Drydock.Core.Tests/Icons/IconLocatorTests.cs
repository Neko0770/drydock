using Drydock.Core.Icons;
using Drydock.Core.Tests.Fakes;

namespace Drydock.Core.Tests.Icons;

public class IconLocatorTests
{
    [Theory]
    [InlineData(@"""C:\Program Files\App\app.exe"",0", @"C:\Program Files\App\app.exe", 0)]
    [InlineData(@"C:\Program Files\App\app.exe,-101", @"C:\Program Files\App\app.exe", -101)]
    [InlineData(@"C:\App\logo.ico", @"C:\App\logo.ico", 0)]
    [InlineData(@"  ""C:\App\recursos.dll"" , 3 ", @"C:\App\recursos.dll", 3)]
    public void Parses_the_declared_icon(string displayIcon, string path, int index)
    {
        Assert.Equal(new IconLocation(path, index), IconLocator.Parse(displayIcon));
    }

    [Theory]
    [InlineData(@"C:\App\logo.png")]
    [InlineData(@"C:\App\")]
    [InlineData("")]
    [InlineData(null)]
    public void Ignores_what_is_not_an_icon_file(string? displayIcon)
    {
        Assert.Null(IconLocator.Parse(displayIcon));
    }

    [Fact]
    public void Uses_the_declared_icon_when_it_exists()
    {
        var app = TestApps.Create("App", installLocation: @"C:\App") with { DisplayIcon = @"C:\App\logo.ico" };

        Assert.Equal(new IconLocation(@"C:\App\logo.ico", 0), IconLocator.Locate(app, new FakeFileProbe(@"C:\App\logo.ico")));
    }

    [Fact]
    public void Gives_nothing_when_the_declared_icon_is_missing_and_there_is_no_exe()
    {
        var app = TestApps.Create("App") with { DisplayIcon = @"C:\App\logo.ico" };

        Assert.Null(IconLocator.Locate(app, new FakeFileProbe()));
    }
}
