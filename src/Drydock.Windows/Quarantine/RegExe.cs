using System.Diagnostics;

namespace Drydock.Windows.Quarantine;

/// <summary>Ejecuta <c>reg.exe</c> (exportar e importar claves) y lanza un error si falla.</summary>
internal static class RegExe
{
    public static void Run(params string[] arguments)
    {
        var start = new ProcessStartInfo("reg.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException("No se pudo iniciar reg.exe.");
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"reg.exe {arguments[0]}: {error.Trim()}");
        }
    }
}
