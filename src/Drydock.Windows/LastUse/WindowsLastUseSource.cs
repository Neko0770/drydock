using Drydock.Core.LastUse;
using Drydock.Windows.Elevation;

namespace Drydock.Windows.LastUse;

/// <summary>
/// Junta las señales de último uso: UserAssist, BAM (si se deja leer) y lo que apunta Drydock; y, en modo preciso, Prefetch y BAM
/// leídos por el helper elevado. El modo preciso pide el UAC una sola vez por sesión (decisión de Angel): si sale bien, se guarda
/// en memoria; si el usuario dice que no, no se vuelve a pedir hasta que se abra Drydock otra vez.
/// </summary>
public sealed class WindowsLastUseSource(ILaunchLog launches, ElevatedQuarantineOperations elevated) : ILastUseSource
{
    private readonly SemaphoreSlim _elevatedLock = new(1, 1);
    private IReadOnlyList<LastUseSignal>? _elevatedSignals;
    private bool _elevatedAsked;

    public async Task<IReadOnlyList<LastUseSignal>> ReadAsync(bool precise, CancellationToken cancellationToken = default)
    {
        var signals = await Task.Run(() =>
        {
            var list = new List<LastUseSignal>(UserAssistReader.Read());
            list.AddRange(BamReader.Read(BamReader.CurrentUserSid()));
            list.AddRange(launches.Read().Select(pair => new LastUseSignal(LastUseSource.Drydock, LastUseKeyKind.AppId, pair.Key, pair.Value)));
            return list;
        }, cancellationToken);

        if (precise && await ElevatedAsync(cancellationToken) is { } extra)
        {
            signals.AddRange(extra);
        }

        return signals;
    }

    private async Task<IReadOnlyList<LastUseSignal>?> ElevatedAsync(CancellationToken cancellationToken)
    {
        await _elevatedLock.WaitAsync(cancellationToken);
        try
        {
            if (!_elevatedAsked && BamReader.CurrentUserSid() is { } sid)
            {
                _elevatedAsked = true; // Un UAC por sesión, diga que sí o que no
                _elevatedSignals = await elevated.ReadLastUseAsync(sid, cancellationToken);
            }

            return _elevatedSignals;
        }
        finally
        {
            _elevatedLock.Release();
        }
    }
}
