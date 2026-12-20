namespace Drydock.Core.Updates;

/// <summary>
/// Lanza la búsqueda de actualizaciones al empezar y luego cada cierto tiempo, sin bloquear la interfaz.
/// El reloj es un <see cref="TimeProvider"/>: en la app es el real y en los tests, uno falso que se adelanta a mano.
/// </summary>
public sealed class UpdateCheckScheduler(TimeProvider time) : IAsyncDisposable, IDisposable
{
    private CancellationTokenSource? _stop;
    private Task _loop = Task.CompletedTask;

    /// <summary>Convierte el ajuste en horas en un intervalo válido (de 1 hora a 1 semana).</summary>
    public static TimeSpan IntervalFromHours(int hours) => TimeSpan.FromHours(Math.Clamp(hours, 1, 168));

    /// <summary>Busca ahora y luego cada <paramref name="interval"/>. Si ya estaba en marcha, vuelve a empezar.</summary>
    public async Task StartAsync(TimeSpan interval, Func<CancellationToken, Task> check)
    {
        ArgumentNullException.ThrowIfNull(check);

        await StopAsync().ConfigureAwait(false);
        _stop = new CancellationTokenSource();
        _loop = RunAsync(interval, check, _stop.Token);
    }

    public async Task StopAsync()
    {
        if (_stop is null)
        {
            return;
        }

        await _stop.CancelAsync().ConfigureAwait(false);
        try
        {
            await _loop.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Parado a propósito
        }

        _stop.Dispose();
        _stop = null;
    }

    public async ValueTask DisposeAsync() => await StopAsync().ConfigureAwait(false);

    /// <summary>Para las búsquedas sin esperar a que termine la que esté en curso (al cerrar la app).</summary>
    public void Dispose() => _stop?.Cancel();

    private async Task RunAsync(TimeSpan interval, Func<CancellationToken, Task> check, CancellationToken cancellationToken)
    {
        await Task.Yield(); // Que StartAsync vuelva al momento

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await check(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // Una búsqueda que falla no para las siguientes
            }

            await Task.Delay(interval, time, cancellationToken).ConfigureAwait(false);
        }
    }
}
