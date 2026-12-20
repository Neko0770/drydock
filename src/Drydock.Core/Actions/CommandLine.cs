namespace Drydock.Core.Actions;

/// <summary>Un comando separado en programa y argumentos, listo para lanzarlo.</summary>
/// <param name="FileName">Programa a ejecutar (ruta o nombre, como <c>msiexec.exe</c>).</param>
/// <param name="Arguments">Argumentos, tal cual; puede estar vacío.</param>
public sealed record CommandLine(string FileName, string Arguments)
{
    /// <summary>Indica si el programa es Windows Installer (<c>msiexec.exe</c>), que tiene sus propios códigos de salida.</summary>
    public bool IsWindowsInstaller
    {
        get
        {
            // No se usa Path.GetFileName porque las rutas son de Windows aunque el código corra en otro sistema (tests)
            var lastSeparator = FileName.LastIndexOfAny(['\\', '/']);
            var name = lastSeparator >= 0 ? FileName[(lastSeparator + 1)..] : FileName;
            return name.Equals("msiexec.exe", StringComparison.OrdinalIgnoreCase) || name.Equals("msiexec", StringComparison.OrdinalIgnoreCase);
        }
    }
}
