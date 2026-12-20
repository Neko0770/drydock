using System.Collections.Concurrent;
using Drydock.Core.Updates;

namespace Drydock.Core.Tests.Fakes;

/// <summary>
/// Actualizador inventado. Cada llamada espera a que el test la termine con <see cref="Finish"/>
/// (o termina al momento si <see cref="Immediate"/> tiene un resultado).
/// </summary>
internal sealed class FakePackageUpdater : IPackageUpdater
{
    private readonly ConcurrentDictionary<string, TaskCompletionSource<UpdateResult>> _pending = new();

    public ConcurrentQueue<string> Calls { get; } = new();

    public UpdateResult? Immediate { get; set; }

    public Exception? Error { get; set; }

    public Task<UpdateResult> UpdateAsync(UpdateRequest request, IProgress<UpdateProgress>? progress, CancellationToken cancellationToken = default)
    {
        Calls.Enqueue(request.PackageId);
        progress?.Report(new UpdateProgress(UpdateStage.Downloading, 0.5));
        if (Error is not null)
        {
            return Task.FromException<UpdateResult>(Error);
        }

        if (Immediate is not null)
        {
            return Task.FromResult(Immediate);
        }

        var completion = new TaskCompletionSource<UpdateResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        cancellationToken.Register(() => completion.TrySetCanceled(cancellationToken));
        _pending[request.PackageId] = completion;
        return completion.Task;
    }

    /// <summary>Espera a que empiece la actualización de un paquete.</summary>
    public async Task WaitForStartAsync(string packageId)
    {
        for (var i = 0; i < 500 && !_pending.ContainsKey(packageId); i++)
        {
            await Task.Delay(10);
        }

        Assert.True(_pending.ContainsKey(packageId), $"No empezó {packageId}");
    }

    public void Finish(string packageId, UpdateResult result)
    {
        Assert.True(_pending.TryRemove(packageId, out var completion));
        completion.SetResult(result);
    }
}
