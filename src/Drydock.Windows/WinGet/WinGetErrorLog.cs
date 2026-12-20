namespace Drydock.Windows.WinGet;

/// <summary>
/// Guarda el último error de WinGet entero (tipo, código y pila de llamadas) en
/// <c>%LocalAppData%\Drydock\winget-error.txt</c>. Solo se guarda en este PC: sirve para diagnosticar.
/// </summary>
internal static class WinGetErrorLog
{
    public static void Write(string step, Exception exception) =>
        WriteText(step, $"0x{exception.HResult:X8} · hilo {Thread.CurrentThread.GetApartmentState()}{Environment.NewLine}{exception}");

    public static void WriteText(string step, string text)
    {
        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Drydock");
            Directory.CreateDirectory(folder);
            var entry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} · paso «{step}» · {text}{Environment.NewLine}{Environment.NewLine}";
            File.AppendAllText(Path.Combine(folder, "winget-error.txt"), entry);
        }
        catch (IOException)
        {
            // Si no se puede escribir, no pasa nada: el mensaje de la interfaz ya dice el paso
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
