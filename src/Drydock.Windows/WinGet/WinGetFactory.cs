using System.Runtime.InteropServices;
using Microsoft.Management.Deployment;

namespace Drydock.Windows.WinGet;

/// <summary>
/// Crea los objetos de la API de WinGet con la librería oficial para apps sin paquete MSIX
/// (<c>Microsoft.Management.Deployment.dll</c>, del paquete NuGet Microsoft.WindowsPackageManager.ComInterop).
/// </summary>
/// <remarks>
/// Al hacer <c>new PackageManager()</c>, C#/WinRT no encuentra la clase registrada en Windows y carga esa librería,
/// que pide el objeto al servidor COM de WinGet (otro proceso). Para pasar sus interfaces entre procesos, Windows lee
/// su definición (<c>Microsoft.Management.Deployment.winmd</c>): como Drydock no tiene paquete MSIX, la busca junto
/// al .exe. Por eso el proyecto copia los dos archivos a la carpeta de salida. Sin el .winmd falla con 0x80073D54.
/// </remarks>
internal static class WinGetFactory
{
    private const int ClassNotRegistered = unchecked((int)0x80040154); // REGDB_E_CLASSNOTREG: WinGet no está instalado

    public static PackageManager CreatePackageManager()
    {
        var manager = Step("crear el gestor", () => new PackageManager());
        // Deja que las ventanas que abra WinGet (UAC, instaladores) salgan delante de Drydock.
        // Si no se puede, WinGet sigue funcionando: solo es comodidad
        Step("permitir primer plano", () => CoAllowSetForegroundWindow(manager, IntPtr.Zero), optional: true);
        return manager;
    }

    public static FindPackagesOptions CreateFindPackagesOptions() => Step("crear opciones de búsqueda", () => new FindPackagesOptions());

    public static CreateCompositePackageCatalogOptions CreateCompositeCatalogOptions() =>
        Step("crear opciones del catálogo", () => new CreateCompositePackageCatalogOptions());

    public static InstallOptions CreateInstallOptions() => Step("crear opciones de instalación", () => new InstallOptions());

    public static DownloadOptions CreateDownloadOptions() => Step("crear opciones de descarga", () => new DownloadOptions());

    public static PackageMatchFilter CreatePackageMatchFilter() => Step("crear filtro", () => new PackageMatchFilter());

    /// <summary>El error dice que WinGet (App Installer) no está instalado.</summary>
    public static bool IsNotInstalled(Exception exception) => exception.HResult == ClassNotRegistered;

    // Ejecuta un paso y, si falla, dice cuál fue y guarda el error completo para poder estudiarlo
    private static TResult Step<TResult>(string name, Func<TResult> action, bool optional = false)
    {
        try
        {
            return action();
        }
        catch (Exception exception) when (!IsNotInstalled(exception))
        {
            WinGetErrorLog.Write(name, exception);
            if (optional)
            {
                return default!;
            }

            throw new COMException($"{name}: {exception.Message}", exception.HResult);
        }
    }

    [DllImport("ole32.dll", ExactSpelling = true, PreserveSig = true)]
    private static extern int CoAllowSetForegroundWindow([MarshalAs(UnmanagedType.IUnknown)] object unknown, IntPtr reserved);
}
