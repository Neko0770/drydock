using System.Runtime.InteropServices;
using System.Text;

namespace Drydock.Windows.WinGet;

/// <summary>
/// Prueba de diagnóstico (temporal): crea el gestor de WinGet y le pide sus interfaces desde varios tipos de hilo,
/// para saber de qué depende el error «Interface not registered» (0x80073D54). Escribe el resultado en el registro de errores.
/// </summary>
internal static class WinGetDiagnostics
{
    private const int NoPackage = 15700; // APPMODEL_ERROR_NO_PACKAGE: el proceso no tiene identidad de paquete

    private static readonly Guid PackageManagerClass = new("C53A4F16-787E-42A4-B304-29EFFB4BF597");
    private static readonly Guid InspectableInterface = new("AF86E2E0-B12D-4C6A-9C5A-D7AA65101E90");
    private static readonly Guid PackageManagerInterface = new("B375E3B9-F2E0-5C93-87A7-B67497F7E593");

    private static int _ran;

    /// <summary>Hace la prueba una sola vez por ejecución de Drydock.</summary>
    public static void RunOnce()
    {
        if (Interlocked.Exchange(ref _ran, 1) == 1)
        {
            return;
        }

        var report = new StringBuilder();
        report.AppendLine($"Identidad de paquete: {PackageIdentity()}");
        report.AppendLine($"Hilo actual ({Thread.CurrentThread.GetApartmentState()}): {Probe()}");
        report.AppendLine($"Hilo nuevo MTA: {OnNewThread(ApartmentState.MTA)}");
        report.AppendLine($"Hilo nuevo STA: {OnNewThread(ApartmentState.STA)}");
        WinGetErrorLog.WriteText("diagnóstico", report.ToString());
    }

    // Crea el gestor y le pide IInspectable (de control) y IPackageManager (la que falla)
    private static string Probe()
    {
        try
        {
            var type = Type.GetTypeFromCLSID(PackageManagerClass);
            if (type is null)
            {
                return "sin clase";
            }

            var instance = Activator.CreateInstance(type)!;
            var unknown = Marshal.GetIUnknownForObject(instance);
            try
            {
                return $"activar OK · IInspectable {Ask(unknown, InspectableInterface)} · IPackageManager {Ask(unknown, PackageManagerInterface)}";
            }
            finally
            {
                Marshal.Release(unknown);
                Marshal.ReleaseComObject(instance);
            }
        }
        catch (Exception exception)
        {
            return $"excepción 0x{exception.HResult:X8} {exception.Message}";
        }
    }

    private static string Ask(IntPtr unknown, Guid interfaceId)
    {
        var result = Marshal.QueryInterface(unknown, interfaceId, out var pointer);
        if (result == 0)
        {
            Marshal.Release(pointer);
            return "OK";
        }

        return $"0x{result:X8}";
    }

    private static string OnNewThread(ApartmentState apartment)
    {
        var result = "sin resultado";
        var thread = new Thread(() => result = Probe()) { IsBackground = true };
        thread.SetApartmentState(apartment);
        thread.Start();
        return thread.Join(TimeSpan.FromSeconds(30)) ? result : "se quedó colgado (30 s)";
    }

    private static string PackageIdentity()
    {
        uint length = 0;
        var error = GetCurrentPackageFullName(ref length, null);
        return error == NoPackage ? "no tiene" : $"tiene (código {error})";
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetCurrentPackageFullName(ref uint length, char[]? name);
}
