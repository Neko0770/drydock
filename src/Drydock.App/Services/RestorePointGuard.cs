using Drydock.Core.SafePoints;
using Drydock.Core.Settings;

namespace Drydock.App.Services;

/// <summary>
/// Antes de un lote (desinstalar varias apps o «Actualizar todo»), pide a Windows un punto de restauración
/// si el ajuste está activado (lo está por defecto). Si falla o el usuario dice que no al UAC, el lote sigue igual.
/// </summary>
public sealed class RestorePointGuard(IRestorePointCreator creator, ISettingsStore settings)
{
    /// <summary>Devuelve <c>null</c> si el ajuste está desactivado.</summary>
    public async Task<RestorePointResult?> BeforeBatchAsync(string description)
    {
        if (!settings.Load().CreateRestorePointBeforeBatches)
        {
            return null;
        }

        return await creator.CreateAsync(description);
    }
}
