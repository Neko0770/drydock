using Drydock.Core.Apps;
using Drydock.Core.Leftovers;
using Drydock.Core.SafePoints;
using Drydock.Core.Tests.Quarantine;
using Drydock.Core.Updates;

namespace Drydock.Core.Tests.Fakes;

internal sealed class FakeCandidateSource(params LeftoverCandidate[] candidates) : ILeftoverCandidateSource
{
    public KnownFolders Folders => QuarantineRulesTests.Folders;

    public Task<IReadOnlyList<LeftoverCandidate>> ReadAsync(InstalledApp app, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<LeftoverCandidate>>(candidates);
}

/// <summary>Finge copiar: apunta lo que le piden y lo devuelve como copiado.</summary>
internal sealed class FakeSafePointFiles : ISafePointFiles
{
    public List<Guid> Deleted { get; } = [];

    public List<SafePointItem> Restored { get; } = [];

    public string FolderFor(Guid pointId) => $@"C:\SP\{pointId:N}";

    public Task<IReadOnlyList<SafePointItem>> CopyAsync(Guid pointId, IReadOnlyList<PlannedCopy> copies, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<SafePointItem>>(copies.Select((copy, index) => new SafePointItem(copy.Kind, copy.Path, $@"{FolderFor(pointId)}\{index}", false, copy.SizeBytes)).ToList());

    public Task<IReadOnlyList<SafePointRestoreResult>> RestoreAsync(IReadOnlyList<SafePointItem> items, CancellationToken cancellationToken = default)
    {
        Restored.AddRange(items);
        return Task.FromResult<IReadOnlyList<SafePointRestoreResult>>(items.Select(item => new SafePointRestoreResult(item, true)).ToList());
    }

    public Task DeleteAsync(Guid pointId, CancellationToken cancellationToken = default)
    {
        Deleted.Add(pointId);
        return Task.CompletedTask;
    }

    public Task<long> TotalBytesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0L);
}

internal sealed class FakeDownloader(bool works = true) : IInstallerDownloader
{
    public List<(string PackageId, string Version)> Calls { get; } = [];

    public List<InstallerChoice?> Installers { get; } = [];

    public Task<string?> DownloadAsync(string packageId, string version, string folder, InstallerChoice? installer, CancellationToken cancellationToken = default)
    {
        Calls.Add((packageId, version));
        Installers.Add(installer);
        return Task.FromResult(works ? $@"{folder}\setup.exe" : null);
    }
}

internal sealed class InMemoryHistoryStore : IActionHistoryStore
{
    public List<HistoryEntry> Entries { get; private set; } = [];

    public Task<IReadOnlyList<HistoryEntry>> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<HistoryEntry>>(Entries.ToList());

    public Task SaveAsync(IReadOnlyList<HistoryEntry> entries, CancellationToken cancellationToken = default)
    {
        Entries = entries.ToList();
        return Task.CompletedTask;
    }
}

internal sealed class FakeUninstaller(UninstallOutcome outcome) : IAppUninstaller
{
    public bool CanUninstall(InstalledApp app) => true;

    public Task<UninstallResult> UninstallAsync(InstalledApp app, CancellationToken cancellationToken = default) => Task.FromResult(new UninstallResult(outcome));
}

internal sealed class FakeReinstaller(ReinstallOutcome outcome = ReinstallOutcome.Completed) : IAppReinstaller
{
    public List<SafePoint> Calls { get; } = [];

    public Task<ReinstallOutcome> ReinstallAsync(SafePoint point, CancellationToken cancellationToken = default)
    {
        Calls.Add(point);
        return Task.FromResult(outcome);
    }
}
