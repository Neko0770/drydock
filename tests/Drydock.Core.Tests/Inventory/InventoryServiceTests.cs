using Drydock.Core.Apps;
using Drydock.Core.Inventory;
using Drydock.Core.Tests.Fakes;

namespace Drydock.Core.Tests.Inventory;

public class InventoryServiceTests
{
    [Fact]
    public async Task LoadAsync_JoinsTheAppsOfEverySource()
    {
        var service = new InventoryService(
        [
            new FakeAppSource("Registro", [TestApps.Create("Beta")]),
            new FakeAppSource("Store", [TestApps.Create("Alpha", source: AppSource.Msix, scope: InstallScope.User)]),
        ]);

        var result = await service.LoadAsync();

        Assert.Equal(new[] { "Alpha", "Beta" }, result.Apps.Select(app => app.Name));
        Assert.Empty(result.Failures);
    }

    [Fact]
    public async Task LoadAsync_KeepsGoing_WhenASourceFails()
    {
        var service = new InventoryService(
        [
            new FakeAppSource("Registro", [TestApps.Create("Beta")]),
            new FakeAppSource("Store", [], new InvalidOperationException("No se pudo leer")),
        ]);

        var result = await service.LoadAsync();

        var app = Assert.Single(result.Apps);
        Assert.Equal("Beta", app.Name);
        var failure = Assert.Single(result.Failures);
        Assert.Equal("Store", failure.SourceName);
        Assert.Equal("No se pudo leer", failure.Message);
    }

    [Fact]
    public async Task LoadAsync_StopsWhenCancelled()
    {
        var service = new InventoryService([new FakeAppSource("Registro", [TestApps.Create("Beta")])]);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.LoadAsync(cancellation.Token));
    }
}
