namespace Drydock.App.Services;

/// <summary>
/// Si Drydock se cierra por un error que nadie esperaba, lo apunta en <c>%LocalAppData%\Drydock\crash.log</c>,
/// para poder adjuntarlo al avisar de un error. Se queda en el PC: Drydock no lo envía a ningún sitio.
/// </summary>
public static class CrashLog
{
    private const long MaxBytes = 512 * 1024; // Si crece mucho, se empieza de nuevo

    public static string FilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Drydock", "crash.log");

    public static void Register()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Write(e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Write(e.Exception);
            e.SetObserved(); // Una tarea olvidada no debe cerrar Drydock
        };
    }

    public static void Write(Exception? exception)
    {
        if (exception is null)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            if (File.Exists(FilePath) && new FileInfo(FilePath).Length > MaxBytes)
            {
                File.Delete(FilePath);
            }

            File.AppendAllText(FilePath, $"--- {DateTimeOffset.Now:O} · Drydock {AppInfo.Version} · {AppInfo.WindowsVersion}{Environment.NewLine}{exception}{Environment.NewLine}");
        }
        catch (Exception writeError) when (writeError is IOException or UnauthorizedAccessException)
        {
            // Si ni siquiera se puede apuntar, no hay nada más que hacer
        }
    }
}
