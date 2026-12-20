using Drydock.Core.Updates;
using Drydock.Data.Database;
using Drydock.Data.Updates;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Drydock.Data.Tests.Updates;

/// <summary>Los almacenes con una base de datos SQLite en memoria (se borra al terminar cada test).</summary>
public sealed class SqliteStoresTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly Func<DrydockDbContext> _createContext;

    public SqliteStoresTests()
    {
        _connection.Open(); // La base en memoria vive mientras la conexión esté abierta
        var options = new DbContextOptionsBuilder<DrydockDbContext>().UseSqlite(_connection).Options;
        _createContext = () => new DrydockDbContext(options);
        using var context = _createContext();
        context.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    private static UpdateQueueItem Item(string packageId, UpdateQueueState state = UpdateQueueState.Pending) => new()
    {
        Id = Guid.NewGuid(),
        PackageId = packageId,
        CatalogName = "winget",
        Name = packageId,
        TargetVersion = "2.0",
        State = state,
    };

    [Fact]
    public async Task Queue_keeps_its_order_and_data()
    {
        var store = new SqliteUpdateQueueStore(_createContext);
        var items = new[] { Item("B"), Item("A", UpdateQueueState.Failed) with { Message = "error 5", Attempts = 2 }, Item("C") };

        await store.SaveAsync(items);
        var loaded = await store.LoadAsync();

        Assert.Equal(items.ToList(), loaded.ToList());
    }

    [Fact]
    public async Task Saving_the_queue_replaces_the_previous_one()
    {
        var store = new SqliteUpdateQueueStore(_createContext);
        await store.SaveAsync([Item("A"), Item("B")]);

        var only = Item("C");
        await store.SaveAsync([only]);

        Assert.Equal(only, Assert.Single(await store.LoadAsync()));
    }

    [Fact]
    public async Task Rules_are_saved_replaced_and_removed()
    {
        var store = new SqliteUpdateRuleStore(_createContext);

        await store.SaveAsync(new UpdateRule("A.App", "A", UpdateRuleKind.SkipVersion, "2.0"));
        await store.SaveAsync(new UpdateRule("A.App", "A", UpdateRuleKind.NeverUpdate));
        await store.SaveAsync(new UpdateRule("B.App", "B", UpdateRuleKind.NeverUpdate));

        var rules = await store.LoadAsync();
        Assert.Equal(2, rules.Count);
        Assert.Equal(new UpdateRule("A.App", "A", UpdateRuleKind.NeverUpdate), rules[0]);

        await store.RemoveAsync("A.App");
        Assert.Equal("B.App", Assert.Single(await store.LoadAsync()).PackageId);
    }
}
