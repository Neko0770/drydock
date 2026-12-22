using Drydock.Core.Updates;

namespace Drydock.Core.Tests.Updates;

public class TransferSpeedMeterTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 22, 20, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Speed_is_what_was_downloaded_since_the_last_sample()
    {
        var meter = new TransferSpeedMeter(capacity: 5);
        meter.Tick(Start);

        meter.Report(1_000_000);
        meter.Report(3_000_000);
        meter.Tick(Start.AddSeconds(2));

        Assert.Equal(1_500_000, meter.CurrentBytesPerSecond);
    }

    [Fact]
    public void A_new_download_counts_from_zero()
    {
        var meter = new TransferSpeedMeter(capacity: 5);
        meter.Tick(Start);
        meter.Report(5_000_000);
        meter.Tick(Start.AddSeconds(1));

        meter.Report(200_000); // La siguiente app de la cola: el número vuelve a empezar
        meter.Tick(Start.AddSeconds(2));

        Assert.Equal(200_000, meter.CurrentBytesPerSecond);
        Assert.Equal(5_000_000, meter.PeakBytesPerSecond);
    }

    [Fact]
    public void The_chart_always_has_the_same_number_of_samples()
    {
        var meter = new TransferSpeedMeter(capacity: 3);
        Assert.Equal(new[] { 0d, 0d, 0d }, meter.Samples);

        for (var second = 0; second < 5; second++)
        {
            meter.Report((second + 1) * 100L);
            meter.Tick(Start.AddSeconds(second + 1));
        }

        Assert.Equal(new[] { 100d, 100d, 100d }, meter.Samples);
    }
}
