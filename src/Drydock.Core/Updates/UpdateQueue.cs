namespace Drydock.Core.Updates;

/// <summary>
/// Cola de actualizaciones: se hacen de una en una, en orden. Se puede reordenar, pausar (termina la actual
/// y no empieza la siguiente), cancelar la actual y reintentar las que fallaron. Cada cambio se guarda en
/// <see cref="IUpdateQueueStore"/>: al volver a abrir Drydock, la cola sigue ahí y lo que se cortó vuelve a pendiente.
/// </summary>
public sealed class UpdateQueue(IPackageUpdater updater, IUpdateQueueStore store)
{
    private readonly Lock _lock = new();
    private readonly SemaphoreSlim _saving = new(1, 1);
    private List<UpdateQueueItem> _items = [];
    private CancellationTokenSource? _current;
    private Task _run = Task.CompletedTask;

    /// <summary>Ha cambiado algo de la cola (elementos, estados o pausa).</summary>
    public event EventHandler? Changed;

    /// <summary>Progreso de la actualización en curso. Puede llegar desde otro hilo.</summary>
    public event EventHandler<UpdateProgress>? ProgressChanged;

    /// <summary>Copia de la cola en su orden.</summary>
    public IReadOnlyList<UpdateQueueItem> Items
    {
        get
        {
            lock (_lock)
            {
                return [.. _items];
            }
        }
    }

    public bool IsPaused { get; private set; }

    public bool IsRunning => !_run.IsCompleted;

    /// <summary>Lee la cola guardada. Lo que estaba en curso cuando se cerró Drydock vuelve a pendiente.</summary>
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        var saved = await store.LoadAsync(cancellationToken).ConfigureAwait(false);
        lock (_lock)
        {
            _items = saved
                .Select(item => item.State == UpdateQueueState.Running ? item with { State = UpdateQueueState.Pending } : item)
                .ToList();
        }

        await SaveAndNotifyAsync().ConfigureAwait(false);
    }

    /// <summary>Añade una actualización al final. Devuelve <c>false</c> si ese paquete ya está esperando o en curso.</summary>
    public async Task<bool> EnqueueAsync(PackageUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);

        lock (_lock)
        {
            if (_items.Any(item => SamePackage(item, update.PackageId) && !item.IsFinished))
            {
                return false;
            }

            _items.RemoveAll(item => SamePackage(item, update.PackageId)); // Los intentos viejos ya no sirven
            _items.Add(new UpdateQueueItem
            {
                Id = Guid.NewGuid(),
                PackageId = update.PackageId,
                CatalogName = update.CatalogName,
                Name = update.Name,
                TargetVersion = update.AvailableVersion,
            });
        }

        await SaveAndNotifyAsync().ConfigureAwait(false);
        return true;
    }

    /// <summary>Mueve un elemento <paramref name="offset"/> puestos (negativo = hacia arriba). El que está en curso no se mueve.</summary>
    public Task MoveAsync(Guid id, int offset) => ChangeAsync(items =>
    {
        var index = items.FindIndex(item => item.Id == id);
        if (index < 0 || items[index].State == UpdateQueueState.Running)
        {
            return false;
        }

        var target = Math.Clamp(index + offset, 0, items.Count - 1);
        if (target == index)
        {
            return false;
        }

        var item = items[index];
        items.RemoveAt(index);
        items.Insert(target, item);
        return true;
    });

    /// <summary>Quita un elemento de la cola. El que está en curso no se puede quitar: hay que cancelarlo.</summary>
    public Task RemoveAsync(Guid id) =>
        ChangeAsync(items => items.RemoveAll(item => item.Id == id && item.State != UpdateQueueState.Running) > 0);

    /// <summary>Vuelve a poner al final, como pendiente, una que falló o se canceló.</summary>
    public Task RetryAsync(Guid id) => ChangeAsync(items =>
    {
        var index = items.FindIndex(item => item.Id == id && item.State is UpdateQueueState.Failed or UpdateQueueState.Cancelled);
        if (index < 0)
        {
            return false;
        }

        var item = items[index] with { State = UpdateQueueState.Pending, Message = null };
        items.RemoveAt(index);
        items.Add(item);
        return true;
    });

    /// <summary>Quita de la lista las que ya terminaron.</summary>
    public Task ClearFinishedAsync() => ChangeAsync(items => items.RemoveAll(item => item.IsFinished) > 0);

    /// <summary>Pausa la cola: la actualización en curso termina, pero no empieza la siguiente.</summary>
    public void Pause()
    {
        IsPaused = true;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Quita la pausa y sigue con las pendientes.</summary>
    public Task ResumeAsync()
    {
        IsPaused = false;
        Changed?.Invoke(this, EventArgs.Empty);
        return StartAsync();
    }

    /// <summary>Cancela la actualización en curso (si el instalador lo permite).</summary>
    public void CancelCurrent()
    {
        lock (_lock)
        {
            _current?.Cancel();
        }
    }

    /// <summary>Empieza a procesar las pendientes si no se está haciendo ya. Devuelve la tarea que las procesa.</summary>
    public Task StartAsync()
    {
        lock (_lock)
        {
            if (_run.IsCompleted)
            {
                _run = Task.Run(RunAsync);
            }

            return _run;
        }
    }

    private async Task RunAsync()
    {
        while (TryTakeNext(out var item, out var cancellation))
        {
            await SaveAndNotifyAsync().ConfigureAwait(false);

            UpdateResult result;
            try
            {
                var progress = new ProgressReporter(value => ProgressChanged?.Invoke(this, value));
                result = await updater.UpdateAsync(new UpdateRequest(item.PackageId, item.CatalogName, item.TargetVersion), progress, cancellation.Token)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                result = new UpdateResult(UpdateOutcome.Cancelled);
            }
            catch (Exception exception)
            {
                result = new UpdateResult(UpdateOutcome.Failed, exception.Message); // Un fallo no para la cola
            }
            finally
            {
                lock (_lock)
                {
                    _current = null;
                }

                cancellation.Dispose();
            }

            lock (_lock)
            {
                var index = _items.FindIndex(existing => existing.Id == item.Id);
                if (index >= 0)
                {
                    _items[index] = _items[index] with { State = ToState(result.Outcome), Message = result.Message };
                }
            }

            await SaveAndNotifyAsync().ConfigureAwait(false);
        }
    }

    private bool TryTakeNext(out UpdateQueueItem item, out CancellationTokenSource cancellation)
    {
        lock (_lock)
        {
            var index = IsPaused ? -1 : _items.FindIndex(existing => existing.State == UpdateQueueState.Pending);
            if (index < 0)
            {
                item = null!;
                cancellation = null!;
                return false;
            }

            item = _items[index] with { State = UpdateQueueState.Running, Attempts = _items[index].Attempts + 1, Message = null };
            _items[index] = item;
            _current = cancellation = new CancellationTokenSource();
            return true;
        }
    }

    private async Task ChangeAsync(Func<List<UpdateQueueItem>, bool> change)
    {
        bool changed;
        lock (_lock)
        {
            changed = change(_items);
        }

        if (changed)
        {
            await SaveAndNotifyAsync().ConfigureAwait(false);
        }
    }

    // Se guarda de uno en uno y siempre la última versión de la cola
    private async Task SaveAndNotifyAsync()
    {
        await _saving.WaitAsync().ConfigureAwait(false);
        try
        {
            await store.SaveAsync(Items).ConfigureAwait(false);
        }
        finally
        {
            _saving.Release();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private static bool SamePackage(UpdateQueueItem item, string packageId) =>
        string.Equals(item.PackageId, packageId, StringComparison.OrdinalIgnoreCase);

    private static UpdateQueueState ToState(UpdateOutcome outcome) => outcome switch
    {
        UpdateOutcome.Completed => UpdateQueueState.Completed,
        UpdateOutcome.RebootRequired => UpdateQueueState.RebootRequired,
        UpdateOutcome.Cancelled => UpdateQueueState.Cancelled,
        _ => UpdateQueueState.Failed,
    };

    // Avisa en el mismo hilo (Progress<T> lo mandaría al hilo de la interfaz, que Core no conoce)
    private sealed class ProgressReporter(Action<UpdateProgress> report) : IProgress<UpdateProgress>
    {
        public void Report(UpdateProgress value) => report(value);
    }
}
