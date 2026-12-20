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

    /// <summary>Caduca igual que la cuarentena (decisión de Angel: el mismo ajuste para los dos).</summary>
    public static bool IsExpired(SafePoint point, DateTimeOffset now, int? retentionDays)
    {
        ArgumentNullException.ThrowIfNull(point);
        return retentionDays is { } days && now - point.CreatedAt >= TimeSpan.FromDays(days);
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
        if (point.IsMsix)
        {
            limits.Add(UndoLimit.MsixNoOldVersions);
            return Reinstall.No;
        }

        if (string.IsNullOrWhiteSpace(point.Version))
        {
            limits.Add(UndoLimit.UnknownVersion);
            return Reinstall.No;
        }

        if (point.Items.Any(item => item.Kind == SafePointItemKind.Installer))
        {
            return Reinstall.Sure;
        }

        if (!string.IsNullOrWhiteSpace(point.WinGetPackageId))
        {
            limits.Add(UndoLimit.InstallerNotSaved);
            return Reinstall.Maybe;
        }

        limits.Add(UndoLimit.CannotReinstall);
        return Reinstall.No;
    }
}
