using Drydock.Core.Apps;

namespace Drydock.Core.Tests.Apps;

public class AppLinksTests
{
    private static InstalledApp App(string? update = null, string? about = null, string? help = null) => new()
    {
        Id = "registry:HKLM64:7-Zip",
        Name = "7-Zip",
        Source = AppSource.Registry,
        Scope = InstallScope.Machine,
        UpdateInfoUrl = update,
        AboutUrl = about,
        HelpUrl = help,
    };

    [Fact]
    public void The_update_page_comes_first() =>
        Assert.Equal("https://www.7-zip.org/download.html", AppLinks.DownloadPage(App("https://www.7-zip.org/download.html", "https://www.7-zip.org/")));

    [Fact]
    public void Addresses_without_https_are_accepted() =>
        Assert.Equal("https://www.7-zip.org/", AppLinks.DownloadPage(App(about: "www.7-zip.org")));

    [Theory]
    [InlineData(@"C:\Program Files\App\help.html")]
    [InlineData("file:///C:/Windows/System32/cmd.exe")]
    [InlineData("javascript:alert(1)")]
    [InlineData("not a link")]
    public void Anything_that_is_not_a_web_page_is_ignored(string url)
    {
        Assert.Null(AppLinks.Normalize(url));
        Assert.Null(AppLinks.OwnPage(App(update: url)));
    }

    [Fact]
    public void Without_a_page_it_searches_for_the_download() =>
        Assert.Equal("https://www.bing.com/search?q=7-Zip%20download", AppLinks.DownloadPage(App()));

    [Fact]
    public void Store_apps_open_their_store_page()
    {
        var app = new InstalledApp
        {
            Id = "msix:Microsoft.WindowsCalculator_8wekyb3d8bbwe",
            Name = "Calculator",
            Source = AppSource.Msix,
            Scope = InstallScope.User,
        };

        var page = AppLinks.DownloadPage(app);

        Assert.Equal("ms-windows-store://pdp/?PFN=Microsoft.WindowsCalculator_8wekyb3d8bbwe", page);
        Assert.True(LinkPolicy.IsSafe(page));
    }
}
