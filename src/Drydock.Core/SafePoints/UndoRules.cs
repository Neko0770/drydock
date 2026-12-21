using Drydock.Core.Leftovers;
using Drydock.Core.Quarantine;

namespace Drydock.Core.SafePoints;

/// <summary>Las reglas de los puntos seguros: qué se podrá deshacer y cuándo caducan.</summary>
public static class UndoRules
{
    /// <summary>
    /// ¿Hasta dónde se podrá deshacer? Hay dos partes: volver a instalar la versión que había y devolver su configuración.
    /// Del todo = las dos; en parte = solo una (o volver a instalar sin instalador guardado); nada = ninguna.
    /// </summary>
    public static UndoAssessment Assess(SafePoint point)
    {
        ArgumentNullException.ThrowIfNull(point);

        var limits = new List<UndoLimit>();
        var hasConfiguration = point.Items.Any(item => item.Kind != SafePointItemKind.Installer);
        if (!hasConfiguration)
        {
            limits.Add(UndoLimit.NoConfigurationSaved);
        }

        if (point.SkippedMachineItems > 0)
        {
            limits.Add(UndoLimit.MachineConfigurationNotSaved);
        }

        var reinstall = CanReinstall(point, limits);

        var level = (reinstall, hasConfiguration) switch
        {
            (Reinstall.Sure, true) when point.SkippedMachineItems == 0 => UndoLevel.Full,
            (Reinstall.No, false) => UndoLevel.None,
            _ => UndoLevel.Partial,
        };

        return new UndoAssessment(level, limits);
    }

    /// <summary>
    /// ¿Se puede deshacer esta línea del historial? Solo las desinstalaciones y actualizaciones que salieron bien,
    /// que no se han deshecho ya y cuyo punto seguro sigue ahí y sirve para algo.
    /// </summary>
    public static bool CanUndo(HistoryEntry entry, DateTimeOffset now, int? retentionDays)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Action != HistoryAction.Undo
            && !entry.Undone
            && entry.Outcome is HistoryOutcome.Completed or HistoryOutcome.RebootRequired
            && entry.SafePoint is { } point
            && !IsExpired(point, now, retentionDays)
            && Assess(point).Level != UndoLevel.None;
    }

    /// <summary>
    /// Lo que se mandó a la cuarentena después de esta desinstalación (los residuos de la misma app, como mucho unas horas después).
    /// Al deshacer la desinstalación se saca de la cuarentena antes de volver a instalar: así todo queda como estaba.
    /// </summary>
    public static IReadOnlyList<QuarantineEntry> QuarantineFor(HistoryEntry entry, IReadOnlyList<QuarantineEntry> quarantine)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(quarantine);
        if (entry.Action != HistoryAction.Uninstall)
        {
            return [];
        }

        return quarantine
            .Where(item => string.Equals(item.AppName, entry.AppName, StringComparison.OrdinalIgnoreCase)
                && item.CreatedAt >= entry.At
                && item.CreatedAt - entry.At <= QuarantineWindow)
            .OrderBy(item => item.CreatedAt)
            .ToList();
    }

    /// <summary>Cuánto después de desinstalar se considera que lo de la cuarentena viene de esa desinstalación.</summary>
    public static readonly TimeSpan QuarantineWindow = TimeSpan.FromHours(6);

    /// <summary>¿Hay con qué volver a instalar la app al deshacer (instalador guardado o paquete de WinGet)?</summary>
    public static bool NeedsReinstall(SafePoint point)
    {
        ArgumentNullException.ThrowIfNull(point);
        return CanReinstall(point, []) != Reinstall.No;
    }

    /// <summary>Caduca igual que la cuarentena (decisión de Angel: el mismo ajuste para los dos).</summary>
    public static bool IsExpired(SafePoint point, DateTimeOffset now, int? retentionDays)
    {
        ArgumentNullException.ThrowIfNull(point);
        return retentionDays is { } days && now - point.CreatedAt >= TimeSpan.FromDays(days);
    }

    /// <summary>
    /// ¿Se puede devolver esta cosa a su sitio? Se comprueba justo antes de escribir: lo original no puede estar protegido
    /// ni necesitar administrador, y la copia tiene que estar dentro de la carpeta de los puntos seguros.
    /// Devuelve el motivo si no se puede, o <c>null</c> si se puede.
    /// </summary>
    public static string? ValidateRestore(SafePointItem item, string storeRoot, KnownFolders folders)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(folders);

        if (item.Kind == SafePointItemKind.Installer)
        {
            return "El instalador no se devuelve a ningún sitio: se ejecuta.";
        }

        var kind = item.Kind switch
        {
            SafePointItemKind.Folder => LeftoverKind.Folder,
            SafePointItemKind.File => LeftoverKind.File,
            _ => LeftoverKind.RegistryKey,
        };

        if (QuarantineRules.NeedsAdmin(kind, item.OriginalPath, folders))
        {
            return "Devolverlo necesitaría administrador.";
        }

        // Las mismas comprobaciones que la cuarentena: nada protegido y la copia dentro de su carpeta
        return QuarantineRules.Validate(new QuarantineOperation(QuarantineAction.Restore, kind, item.OriginalPath, item.StoredPath), storeRoot, folders);
    }

    private enum Reinstall
    {
        No,

        /// <summary>Se puede intentar, pero puede fallar (hay que descargar esa versión).</summary>
        Maybe,

        Sure,
    }

    private static Reinstall CanReinstall(SafePoint point, List<UndoLimit> limits)
    {
        var hasPackage = !string.IsNullOrWhiteSpace(point.WinGetPackageId);

        // Al deshacer una desinstalación, si no se puede la versión exacta, la última de WinGet también sirve:
        // lo importante es que la app vuelva
        var latestIsEnough = point.Reason == SafePointReason.Uninstall && hasPackage;

        if (point.IsMsix)
        {
            limits.Add(UndoLimit.MsixNoOldVersions);
            return latestIsEnough ? Reinstall.Maybe : Reinstall.No;
        }

        if (string.IsNullOrWhiteSpace(point.Version))
        {
            limits.Add(UndoLimit.UnknownVersion);
            return latestIsEnough ? Reinstall.Maybe : Reinstall.No;
        }

        if (point.Items.Any(item => item.Kind == SafePointItemKind.Installer))
        {
            return Reinstall.Sure;
        }

        if (hasPackage)
        {
            limits.Add(UndoLimit.InstallerNotSaved);
            return Reinstall.Maybe;
        }

        limits.Add(UndoLimit.CannotReinstall);
        return Reinstall.No;
    }
}
