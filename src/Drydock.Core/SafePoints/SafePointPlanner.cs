using Drydock.Core.Apps;
using Drydock.Core.Leftovers;
using Drydock.Core.Quarantine;

namespace Drydock.Core.SafePoints;

/// <summary>Algo que hay que copiar en el punto seguro.</summary>
public sealed record PlannedCopy(SafePointItemKind Kind, string Path, long? SizeBytes = null);

/// <summary>Lo que se va a copiar de una app y lo que se deja fuera.</summary>
/// <param name="SkippedMachineItems">Configuración de toda la máquina que se ha encontrado pero no se copia.</param>
public sealed record SafePointPlan(IReadOnlyList<PlannedCopy> Copies, int SkippedMachineItems)
{
    /// <summary>Lo que ocupa lo que se sabe (sin el instalador, que se descarga después).</summary>
    public long KnownBytes => Copies.Sum(copy => copy.SizeBytes ?? 0);
}

/// <summary>
/// Decide qué configuración de una app se guarda en su punto seguro. Reutiliza las reglas de los residuos:
/// la configuración de una app son los mismos sitios donde quedan sus residuos (AppData, ProgramData y sus claves),
/// pero mirados antes de desinstalar.
/// </summary>
/// <remarks>
/// Solo se copia lo del usuario (su carpeta y <c>HKCU</c>), porque se puede leer y devolver sin administrador.
/// Lo de toda la máquina (ProgramData, <c>HKLM</c>) no: devolverlo necesitaría el helper elevado, y su copia
/// tendría que estar en una carpeta solo de administradores. Además, eso suele volver a crearlo el instalador.
/// </remarks>
public static class SafePointPlanner
{
    // La carpeta de instalación y la entrada de «Aplicaciones» no son configuración: las vuelve a poner el instalador
    private static readonly HashSet<LeftoverLocation> ConfigurationLocations =
    [
        LeftoverLocation.AppDataRoaming,
        LeftoverLocation.AppDataLocal,
        LeftoverLocation.ProgramData,
        LeftoverLocation.RegistrySoftware,
    ];

    /// <param name="app">La app, todavía instalada.</param>
    /// <param name="candidates">Lo que hay en el disco y en el registro (lo lee Drydock.Windows).</param>
    /// <param name="installed">Todas las apps instaladas, esta incluida.</param>
    public static SafePointPlan Plan(InstalledApp app, IReadOnlyList<LeftoverCandidate> candidates, IReadOnlyList<InstalledApp> installed, KnownFolders folders)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(installed);
        ArgumentNullException.ThrowIfNull(folders);

        var configuration = candidates.Where(candidate => ConfigurationLocations.Contains(candidate.Location)).ToList();

        // Las mismas reglas que los residuos: nada protegido, nada de otras apps y solo lo bastante seguro
        var found = LeftoverScanner.Scan(app, configuration, installed, folders)
            .Where(leftover => leftover.Confidence >= LeftoverConfidence.Medium)
            .ToList();

        var copies = new List<PlannedCopy>();
        var skipped = 0;
        foreach (var leftover in found)
        {
            if (QuarantineRules.NeedsAdmin(leftover.Kind, leftover.Path, folders))
            {
                skipped++;
                continue;
            }

            copies.Add(new PlannedCopy(KindOf(leftover.Kind), leftover.Path, leftover.SizeBytes));
        }

        return new SafePointPlan(copies, skipped);
    }

    private static SafePointItemKind KindOf(LeftoverKind kind) => kind switch
    {
        LeftoverKind.Folder => SafePointItemKind.Folder,
        LeftoverKind.File => SafePointItemKind.File,
        _ => SafePointItemKind.RegistryKey,
    };
}
