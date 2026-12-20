using Drydock.Core.SafePoints;
using Drydock.Data.SafePoints;

namespace Drydock.Data.Tests.SafePoints;

public sealed class JsonHistoryStoreTests : IDisposable
{
    private readonly string _file = Path.Combine(Path.GetTempPath(), "drydock-history-" + Guid.NewGuid().ToString("N") + ".json");

    public void Dispose()
    {
        if (File.Exists(_file))
        {
            File.Delete(_file);
        }
    }

    [Fact]
    public async Task Saves_and_loads_entries_with_their_safe_point()
    {
        var store = new JsonHistoryStore(_file);
        var now = new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
        var item = new SafePointItem(SafePointItemKind.Folder, @"C:\Users\Ana\AppData\Roaming\App", @"C:\SP\1\0", RequiresAdmin: false, 42);
        var point = new SafePoint(Guid.NewGuid(), "app", "App", "1.0", "Acme.App", false, SafePointReason.Update, now, [item], SkippedMachineItems: 1);
        var entry = new HistoryEntry(Guid.NewGuid(), now, HistoryAction.Update, "App", "1.0", "2.0", HistoryOutcome.Completed, point);

        await store.SaveAsync([entry]);
        var loaded = Assert.Single(await store.LoadAsync());

        Assert.Equal(entry.Id, loaded.Id);
        Assert.Equal(HistoryAction.Update, loaded.Action);
        Assert.NotNull(loaded.SafePoint);
        Assert.Equal(1, loaded.SafePoint.SkippedMachineItems);
        Assert.Equal(42, Assert.Single(loaded.SafePoint.Items).SizeBytes);
    }

    [Fact]
    public async Task No_file_is_an_empty_history()
    {
        Assert.Empty(await new JsonHistoryStore(_file).LoadAsync());
    }
}
