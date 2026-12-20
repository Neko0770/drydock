using Drydock.Core.Tests.Fakes;
using Drydock.Core.Updates;

namespace Drydock.Core.Tests.Updates;

public class UpdateQueueTests
{
    private static readonly UpdateResult Ok = new(UpdateOutcome.Completed);

    private static PackageUpdate Update(string packageId) => new()
    {
        PackageId = packageId,
        CatalogName = "winget",
        Name = packageId,
        InstalledVersion = "1.0",
        AvailableVersion = "2.0",
    };

    private static UpdateQueueItem Item(string packageId, UpdateQueueState state) => new()
    {
        Id = Guid.NewGuid(),
        PackageId = packageId,
        CatalogName = "winget",
        Name = packageId,
        State = state,
    };

    private static UpdateQueueState StateOf(UpdateQueue queue, string packageId) =>
        queue.Items.Single(item => item.PackageId == packageId).State;

    [Fact]
    public async Task Load_turns_interrupted_updates_back_into_pending()
    {
        var store = new FakeQueueStore(Item("A", UpdateQueueState.Running), Item("B", UpdateQueueState.Failed));
        var queue = new UpdateQueue(new FakePackageUpdater(), store);

        await queue.LoadAsync();

        Assert.Equal(UpdateQueueState.Pending, StateOf(queue, "A"));
        Assert.Equal(UpdateQueueState.Failed, StateOf(queue, "B"));
        Assert.Equal(UpdateQueueState.Pending, store.Saved[0].State);
    }

    [Fact]
    public async Task Enqueue_refuses_a_package_that_is_already_waiting()
    {
        var store = new FakeQueueStore();
        var queue = new UpdateQueue(new FakePackageUpdater(), store);

        Assert.True(await queue.EnqueueAsync(Update("A")));
        Assert.False(await queue.EnqueueAsync(Update("a")));

        var item = Assert.Single(store.Saved);
        Assert.Equal("2.0", item.TargetVersion);
    }

    [Fact]
    public async Task Runs_one_at_a_time_in_order()
    {
        var updater = new FakePackageUpdater();
        var store = new FakeQueueStore();
        var queue = new UpdateQueue(updater, store);
        await queue.EnqueueAsync(Update("A"));
        await queue.EnqueueAsync(Update("B"));

        var run = queue.StartAsync();
        await updater.WaitForStartAsync("A");
        Assert.Equal(UpdateQueueState.Running, StateOf(queue, "A"));
        Assert.Equal(UpdateQueueState.Pending, StateOf(queue, "B"));

        updater.Finish("A", new UpdateResult(UpdateOutcome.RebootRequired));
        await updater.WaitForStartAsync("B");
        updater.Finish("B", Ok);
        await run;

        Assert.Equal(new[] { "A", "B" }, updater.Calls.ToList());
        Assert.Equal(UpdateQueueState.RebootRequired, StateOf(queue, "A"));
        Assert.Equal(UpdateQueueState.Completed, StateOf(queue, "B"));
        Assert.Equal(1, queue.Items[0].Attempts);
        Assert.Equal(UpdateQueueState.Completed, store.Saved[1].State); // Guardado al terminar
    }

    [Fact]
    public async Task A_failure_does_not_stop_the_queue_and_can_be_retried()
    {
        var updater = new FakePackageUpdater { Error = new InvalidOperationException("instalador roto") };
        var queue = new UpdateQueue(updater, new FakeQueueStore());
        await queue.EnqueueAsync(Update("A"));
        await queue.EnqueueAsync(Update("B"));

        await queue.StartAsync();

        var failed = queue.Items[0];
        Assert.Equal(UpdateQueueState.Failed, failed.State);
        Assert.Equal("instalador roto", failed.Message);
        Assert.Equal(UpdateQueueState.Failed, StateOf(queue, "B"));

        updater.Error = null;
        updater.Immediate = Ok;
        await queue.RetryAsync(failed.Id);
        Assert.Equal("A", queue.Items[^1].PackageId); // Vuelve al final
        await queue.StartAsync();

        Assert.Equal(UpdateQueueState.Completed, StateOf(queue, "A"));
        Assert.Equal(2, queue.Items.Single(item => item.PackageId == "A").Attempts);
    }

    [Fact]
    public async Task Pause_lets_the_current_one_finish_but_does_not_start_the_next()
    {
        var updater = new FakePackageUpdater();
        var queue = new UpdateQueue(updater, new FakeQueueStore());
        await queue.EnqueueAsync(Update("A"));
        await queue.EnqueueAsync(Update("B"));

        var run = queue.StartAsync();
        await updater.WaitForStartAsync("A");
        queue.Pause();
        updater.Finish("A", Ok);
        await run;

        Assert.Equal(UpdateQueueState.Pending, StateOf(queue, "B"));

        updater.Immediate = Ok;
        await queue.ResumeAsync();
        Assert.Equal(UpdateQueueState.Completed, StateOf(queue, "B"));
    }

    [Fact]
    public async Task Cancel_current_marks_it_as_cancelled()
    {
        var updater = new FakePackageUpdater();
        var queue = new UpdateQueue(updater, new FakeQueueStore());
        await queue.EnqueueAsync(Update("A"));

        var run = queue.StartAsync();
        await updater.WaitForStartAsync("A");
        queue.CancelCurrent();
        await run;

        Assert.Equal(UpdateQueueState.Cancelled, StateOf(queue, "A"));
    }

    [Fact]
    public async Task Move_and_remove_change_the_pending_items()
    {
        var queue = new UpdateQueue(new FakePackageUpdater(), new FakeQueueStore());
        await queue.EnqueueAsync(Update("A"));
        await queue.EnqueueAsync(Update("B"));
        await queue.EnqueueAsync(Update("C"));

        await queue.MoveAsync(queue.Items[2].Id, -2);
        Assert.Equal(new[] { "C", "A", "B" }, queue.Items.Select(item => item.PackageId).ToList());

        await queue.MoveAsync(queue.Items[0].Id, 10);
        Assert.Equal(new[] { "A", "B", "C" }, queue.Items.Select(item => item.PackageId).ToList());

        await queue.RemoveAsync(queue.Items[1].Id);
        Assert.Equal(new[] { "A", "C" }, queue.Items.Select(item => item.PackageId).ToList());
    }

    [Fact]
    public async Task The_running_update_cannot_be_moved_or_removed()
    {
        var updater = new FakePackageUpdater();
        var queue = new UpdateQueue(updater, new FakeQueueStore());
        await queue.EnqueueAsync(Update("A"));
        await queue.EnqueueAsync(Update("B"));

        var run = queue.StartAsync();
        await updater.WaitForStartAsync("A");
        var running = queue.Items[0].Id;
        await queue.MoveAsync(running, 1);
        await queue.RemoveAsync(running);

        Assert.Equal("A", queue.Items[0].PackageId);
        Assert.Equal(2, queue.Items.Count);

        updater.Immediate = Ok;
        updater.Finish("A", Ok);
        await run;
    }

    [Fact]
    public async Task Clear_finished_keeps_only_what_is_left_to_do()
    {
        var store = new FakeQueueStore(Item("A", UpdateQueueState.Completed), Item("B", UpdateQueueState.Pending), Item("C", UpdateQueueState.Failed));
        var queue = new UpdateQueue(new FakePackageUpdater(), store);
        await queue.LoadAsync();

        await queue.ClearFinishedAsync();

        Assert.Equal("B", Assert.Single(queue.Items).PackageId);
    }

    [Fact]
    public async Task Reports_progress_of_the_current_update()
    {
        var updater = new FakePackageUpdater { Immediate = Ok };
        var queue = new UpdateQueue(updater, new FakeQueueStore());
        var reports = new List<UpdateProgress>();
        queue.ProgressChanged += (_, progress) => reports.Add(progress);
        await queue.EnqueueAsync(Update("A"));

        await queue.StartAsync();

        Assert.Equal(new UpdateProgress(UpdateStage.Downloading, 0.5), Assert.Single(reports));
    }
}
