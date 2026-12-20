using Drydock.Core.Leftovers;
using Drydock.Core.Quarantine;
using Drydock.Data.Quarantine;

namespace Drydock.Data.Tests.Quarantine;

public sealed class JsonQuarantineStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "drydock-q-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public async Task Saves_and_loads_the_entries()
    {
        var store = new JsonQuarantineStore(Path.Combine(_folder, "quarantine.json"));
        var entry = new QuarantineEntry(
            Guid.NewGuid(),
            "Acme Player",
            new DateTimeOffset(2026, 12, 20, 18, 0, 0, TimeSpan.FromHours(1)),
            [new QuarantinedItem(LeftoverKind.RegistryKey, @"HKCU\Software\Acme", @"C:\Q\x\0.reg", false, 10)]);

        await store.SaveAsync([entry]);
        var loaded = Assert.Single(await store.LoadAsync());

        Assert.Equal(entry.Id, loaded.Id);
        Assert.Equal(entry.CreatedAt, loaded.CreatedAt);
        Assert.Equal(entry.Items[0], loaded.Items[0]);
    }

    [Fact]
    public async Task No_file_means_an_empty_quarantine()
    {
        Assert.Empty(await new JsonQuarantineStore(Path.Combine(_folder, "nada.json")).LoadAsync());
    }
}
