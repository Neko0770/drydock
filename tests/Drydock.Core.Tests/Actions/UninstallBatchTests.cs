using Drydock.Core.Apps;
using Drydock.Core.Tests.Fakes;

namespace Drydock.Core.Tests.Actions;

public class UninstallBatchTests
{
    private sealed class FakeUninstaller(params (string Name, UninstallOutcome Outcome)[] outcomes) : IAppUninstaller
    {
        public List<string> Calls { get; } = [];

        public bool CanUninstall(InstalledApp app) => outcomes.Any(outcome => outcome.Name == app.Name);

        public Task<UninstallResult> UninstallAsync(InstalledApp app, CancellationToken cancellationToken = default)
        {
            Calls.Add(app.Name);
            return Task.FromResult(new UninstallResult(outcomes.Single(outcome => outcome.Name == app.Name).Outcome));
        }
    }

    [Fact]
    public async Task Uninstalls_one_after_another_and_keeps_going_after_a_cancel()
    {
        var uninstaller = new FakeUninstaller(("A", UninstallOutcome.Cancelled), ("B", UninstallOutcome.Completed), ("C", UninstallOutcome.RebootRequired));
        var reports = new List<BatchUninstallProgress>();
        var apps = new[] { TestApps.Create("A"), TestApps.Create("B"), TestApps.Create("Sin desinstalador"), TestApps.Create("C") };

        var results = await new UninstallBatch(uninstaller).RunAsync(apps, new SyncProgress<BatchUninstallProgress>(reports.Add));

        Assert.Equal(new[] { "A", "B", "C" }, uninstaller.Calls);
        Assert.Equal(UninstallOutcome.Failed, results[2].Result.Outcome);
        Assert.Equal(new[] { "B", "C" }, UninstallBatch.Uninstalled(results).Select(app => app.Name).ToList());
        Assert.Equal(new[] { 1, 2, 4 }, reports.Select(report => report.Number).ToList());
        Assert.All(reports, report => Assert.Equal(4, report.Total));
    }

    private sealed class SyncProgress<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }
}
