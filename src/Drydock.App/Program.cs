using Avalonia;
using System;
using Drydock.App.Services;
using Velopack;

namespace Drydock.App;

sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    // Solo un Drydock a la vez (dos a la vez usarían la misma cola y la misma base de datos)
    private const string InstanceName = "Local\\Drydock-Neko0770";

    /// <summary>Otro Drydock que se abre avisa con esto al que ya está abierto, para que salga delante.</summary>
    public static EventWaitHandle? ShowSignal { get; private set; }

    [STAThread]
    public static void Main(string[] args)
    {
        // Velopack va lo primero: al instalar, desinstalar o actualizar, Windows abre Drydock con argumentos
        // especiales y esto los atiende (y cierra el proceso) antes de que arranque la interfaz
        VelopackApp.Build().Run();
        CrashLog.Register();

        using var instance = new Mutex(true, InstanceName + "-instance", out var isFirst);
        if (!isFirst)
        {
            try
            {
                using var signal = EventWaitHandle.OpenExisting(InstanceName + "-show");
                signal.Set();
            }
            catch (WaitHandleCannotBeOpenedException)
            {
                // El otro todavía está arrancando: no pasa nada
            }

            return;
        }

        using var show = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceName + "-show");
        ShowSignal = show;
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
