using Drydock.Core.Apps;
using Drydock.Core.Inventory;
using Drydock.Core.LastUse;
using Drydock.Core.Tests.Fakes;

namespace Drydock.Core.Tests.LastUse;

public class ForgottenAppsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);

    private static readonly InstalledApp Small = TestApps.Create("Pequeña", estimatedSizeBytes: 10);
    private static readonly InstalledApp Big = TestApps.Create("Grande", estimatedSizeBytes: 1000);
    private static readonly InstalledApp Recent = TestApps.Create("Reciente", estimatedSizeBytes: 5000);
    private static readonly InstalledApp Unknown = TestApps.Create("Sin datos", estimatedSizeBytes: 9000);

    private static LastUseInfo? LastUseOf(InstalledApp app) => app.Name switch
    {
        "Pequeña" => new LastUseInfo(Now.AddDays(-200), LastUseSource.UserAssist),
        "Grande" => new LastUseInfo(Now.AddDays(-120), LastUseSource.Prefetch),
        "Reciente" => new LastUseInfo(Now.AddDays(-2), LastUseSource.Bam),
        _ => null,
    };

    [Fact]
    public void Forgotten_apps_are_the_unused_ones_biggest_first()
    {
        var result = AppQuery.Apply([Small, Big, Recent, Unknown], new AppFilter { OnlyForgotten = true }, lastUseOf: LastUseOf, now: Now);

        Assert.Equal(new[] { "Grande", "Pequeña" }, result.Select(app => app.Name));
    }

    [Fact]
    public void Sorting_by_last_use_puts_the_unknown_ones_last()
    {
        var result = AppQuery.Apply([Unknown, Small, Recent, Big], new AppFilter { SortBy = AppSortField.LastUse, Descending = true }, lastUseOf: LastUseOf, now: Now);

        Assert.Equal(new[] { "Reciente", "Grande", "Pequeña", "Sin datos" }, result.Select(app => app.Name));
    }
}
