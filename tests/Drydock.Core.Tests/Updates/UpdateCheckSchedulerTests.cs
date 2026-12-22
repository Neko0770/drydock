using Drydock.Core.Tests.Fakes;
using Drydock.Core.Updates;

namespace Drydock.Core.Tests.Updates;

public class UpdateCheckSchedulerTests
{
    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var i = 0; i < 300 && !condition(); i++)
        {
            await Task.Delay(10);
        }

        Assert.True(condition());
    }

    [Fact]
    public async Task Checks_at_start_and_then_every_interval()
    {
        var clock = new ManualTimeProvider();
        await using var scheduler = new UpdateCheckScheduler(clock);
        var checks = 0;

        await scheduler.StartAsync(TimeSpan.FromHours(6), _ =>
        {
            Interlocked.Increment(ref checks);
            return Task.CompletedTask;
        });
        await WaitUntilAsync(() => Volatile.Read(ref checks) == 1);
        await WaitUntilAsync(() => clock.PendingTimers > 0); // Si no, el reloj avanza antes de que empiece la espera

        clock.Advance(TimeSpan.FromHours(5));
        await Task.Delay(50);
        Assert.Equal(1, Volatile.Read(ref checks));

        clock.Advance(TimeSpan.FromHours(1));
        await WaitUntilAsync(() => Volatile.Read(ref checks) == 2);
    }

    [Fact]
    public async Task A_failing_check_does_not_stop_the_next_ones()
    {
        var clock = new ManualTimeProvider();
        await using var scheduler = new UpdateCheckScheduler(clock);
        var checks = 0;

        await scheduler.StartAsync(TimeSpan.FromHours(1), _ =>
        {
            Interlocked.Increment(ref checks);
            throw new InvalidOperationException("sin red");
        });
        await WaitUntilAsync(() => Volatile.Read(ref checks) == 1);
        await WaitUntilAsync(() => clock.PendingTimers > 0);

        clock.Advance(TimeSpan.FromHours(1));
        await WaitUntilAsync(() => Volatile.Read(ref checks) == 2);
    }

    [Fact]
    public async Task Stop_ends_the_checks()
    {
        var clock = new ManualTimeProvider();
        var scheduler = new UpdateCheckScheduler(clock);
        var checks = 0;
        await scheduler.StartAsync(TimeSpan.FromHours(1), _ =>
        {
            Interlocked.Increment(ref checks);
            return Task.CompletedTask;
        });
        await WaitUntilAsync(() => Volatile.Read(ref checks) == 1);

        await scheduler.StopAsync();
        clock.Advance(TimeSpan.FromHours(3));
        await Task.Delay(50);

        Assert.Equal(1, Volatile.Read(ref checks));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(6, 6)]
    [InlineData(1000, 168)]
    public void Interval_is_kept_between_one_hour_and_one_week(int hours, int expected)
    {
        Assert.Equal(TimeSpan.FromHours(expected), UpdateCheckScheduler.IntervalFromHours(hours));
    }
}
