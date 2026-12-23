namespace Drydock.Core.Updates;

/// <summary>Por qué conviene mirar una actualización antes de instalarla.</summary>
public enum UpdateCautionKind
{
    /// <summary>Normal: entra en «Actualizar todo».</summary>
    None,

    /// <summary>Cambia el primer número de la versión (por ejemplo, de la 5 a la 6): puede cambiar mucho o romper cosas.</summary>
    MajorVersion,

    /// <summary>
    /// Es un entorno de programación o una base de datos (Python, Java, Node, PostgreSQL…) y cambia de rama
    /// (por ejemplo, Python 3.12 → 3.13): los proyectos y datos que dependen de ella pueden dejar de funcionar.
    /// </summary>
    RuntimeBranch,
}

/// <summary>
/// Qué actualizaciones se quedan fuera de «Actualizar todo» por precaución (decisión de Angel). Se pueden instalar
/// una a una o marcándolas. Los arreglos dentro de la misma rama (Python 3.13.3 → 3.13.5) sí entran: suelen ser de seguridad.
/// </summary>
public static class UpdateCaution
{
    // Paquetes de WinGet de entornos de programación y bases de datos (el principio de su id)
    private static readonly string[] RuntimePrefixes =
    [
        "Python.Python", "Oracle.JDK", "Oracle.JavaRuntimeEnvironment", "EclipseAdoptium.", "Microsoft.OpenJDK", "Amazon.Corretto",
        "Azul.Zulu", "BellSoft.Liberica", "OpenJS.NodeJS", "Microsoft.DotNet.", "GoLang.Go", "Rustlang.", "RubyInstallerTeam.",
        "PostgreSQL.", "Oracle.MySQL", "MariaDB.", "MongoDB.Server", "Microsoft.SQLServer", "PHP.PHP", "Erlang.", "JuliaComputing.",
    ];

    // Los que marcan su rama solo con el primer número: en PostgreSQL (desde la 10) 16.4 → 16.6 es un arreglo, no otra rama
    private static readonly string[] MajorOnlyBranchPrefixes = ["PostgreSQL."];

    public static UpdateCautionKind Assess(PackageUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);
        if (Parts(update.InstalledVersion) is not { Length: > 0 } installed || Parts(update.AvailableVersion) is not { Length: > 0 } available)
        {
            return UpdateCautionKind.None; // Sin las dos versiones no se puede comparar
        }

        if (installed[0] != available[0])
        {
            return UpdateCautionKind.MajorVersion;
        }

        var isRuntime = RuntimePrefixes.Any(prefix => update.PackageId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        var branchIsMajorOnly = MajorOnlyBranchPrefixes.Any(prefix => update.PackageId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        return isRuntime && !branchIsMajorOnly && installed.Length > 1 && available.Length > 1 && installed[1] != available[1]
            ? UpdateCautionKind.RuntimeBranch
            : UpdateCautionKind.None;
    }

    /// <summary>Las que entran en «Actualizar todo».</summary>
    public static IReadOnlyList<PackageUpdate> Safe(IEnumerable<PackageUpdate> updates) =>
        [.. updates.Where(update => Assess(update) == UpdateCautionKind.None)];

    // "v21.0.5+11" → [21, 0, 5]: solo los números del principio de cada parte
    private static long[]? Parts(string? version)
    {
        if (string.IsNullOrWhiteSpace(version))
        {
            return null;
        }

        var numbers = new List<long>();
        foreach (var part in version.Trim().TrimStart('v', 'V').Split('.', '-', '+', '_', ' '))
        {
            var digits = new string(part.TakeWhile(char.IsDigit).ToArray());
            if (digits.Length == 0 || !long.TryParse(digits, out var number))
            {
                break;
            }

            numbers.Add(number);
        }

        return [.. numbers];
    }
}
