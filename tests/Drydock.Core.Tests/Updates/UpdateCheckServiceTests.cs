using Drydock.Core.Tests.Fakes;
using Drydock.Core.Updates;

namespace Drydock.Core.Tests.Updates;

public class UpdateCheckServiceTests
{
    private static readonly WinGetPackageInfo Outdated = new()
    {
        Id = "A.App",
        Name = "A",
        CatalogName = "winget",
        InstalledVersion = "1.0",
        AvailableVersion = "2.0",
        IsUpdateAvailable = true,
    };

    [Fact]
    public async Task Returns_updates_applying_the_user_rules()
    {
        var other = Outdated with { Id = "B.App", Name = "B" };
        var service = new UpdateCheckService(
            new FakePackageCatalog(new WinGetReadResult(WinGetReadStatus.Ok, [Outdated, other])),
            new FakeRuleStore(new UpdateRule("B.App", "B", UpdateRuleKind.NeverUpdate)));

        var result = await service.CheckAsync([]);

        Assert.Equal(WinGetReadStatus.Ok, result.Status);
        Assert.Equal("A.App", Assert.Single(result.Updates).PackageId);
        Assert.Equal(2, result.PackagesRead);
    }

    [Fact]
    public async Task Reports_when_winget_is_not_installed()
    {
        var service = new UpdateCheckService(new FakePackageCatalog(WinGetReadResult.NotInstalled()), new FakeRuleStore());

        var result = await service.CheckAsync([]);

        Assert.Equal(WinGetReadStatus.NotInstalled, result.Status);
        Assert.Empty(result.Updates);
    }

    [Fact]
    public async Task Turns_unexpected_errors_into_a_failed_status()
    {
        var service = new UpdateCheckService(new FakePackageCatalog(error: new InvalidOperationException("roto")), new FakeRuleStore());

        var result = await service.CheckAsync([]);

        Assert.Equal(WinGetReadStatus.Failed, result.Status);
        Assert.Equal("roto", result.ErrorMessage);
    }
}
