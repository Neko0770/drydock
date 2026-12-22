namespace Drydock.Core.Updates;

/// <summary>
/// Calcula la velocidad de descarga a partir de lo que va diciendo WinGet («llevo X bytes») y guarda
/// las últimas muestras para la gráfica del panel. Se le pasa la hora: así se puede probar sin esperar.
/// </summary>
public sealed class TransferSpeedMeter(int capacity = 60)
{
    private readonly Queue<double> _samples = new();
    private long? _lastBytes;
    private long _pendingBytes;
    private DateTimeOffset? _lastTick;

    /// <summary>Bytes por segundo de la última muestra.</summary>
    public double CurrentBytesPerSecond { get; private set; }

    /// <summary>La muestra más alta que se ve en la gráfica.</summary>
    public double PeakBytesPerSecond => _samples.Count == 0 ? 0 : _samples.Max();

    /// <summary>Las muestras (bytes por segundo), de la más antigua a la más nueva. Siempre hay <c>capacity</c>.</summary>
    public IReadOnlyList<double> Samples => [.. Enumerable.Repeat(0d, Math.Max(0, capacity - _samples.Count)), .. _samples];

    /// <summary>
    /// WinGet dice cuánto lleva descargado. Si el número baja, es otra descarga (la siguiente app de la cola):
    /// lo que lleve la nueva cuenta entero.
    /// </summary>
    public void Report(long bytesDownloaded)
    {
        if (bytesDownloaded < 0)
        {
            return;
        }

        _pendingBytes += _lastBytes is { } last && bytesDownloaded >= last ? bytesDownloaded - last : bytesDownloaded;
        _lastBytes = bytesDownloaded;
    }

    /// <summary>Se acabó la descarga actual: la próxima empieza de cero.</summary>
    public void ResetDownload() => _lastBytes = null;

    /// <summary>Cierra una muestra (se llama cada segundo, más o menos) con lo descargado desde la anterior.</summary>
    public void Tick(DateTimeOffset now)
    {
        var seconds = _lastTick is { } previous ? (now - previous).TotalSeconds : 1;
        _lastTick = now;
        CurrentBytesPerSecond = seconds > 0 ? _pendingBytes / seconds : 0;
        _pendingBytes = 0;

        _samples.Enqueue(CurrentBytesPerSecond);
        while (_samples.Count > capacity)
        {
            _samples.Dequeue();
        }
    }
}
