using System.Runtime.InteropServices;
using Microsoft.Management.Deployment;
using WinRT;

namespace Drydock.Windows.WinGet;

/// <summary>
/// Crea los objetos de la API COM de WinGet. WinGet es un servidor COM fuera del proceso (lo instala App Installer).
/// Se crean igual que en el módulo de PowerShell Microsoft.WinGet.Client, que sí funciona en este PC:
/// el COM de .NET crea el objeto por su CLSID y C#/WinRT lo envuelve pidiendo su interfaz exacta (IID).
/// </summary>
internal static class WinGetFactory
{
    private const int ClassNotRegistered = unchecked((int)0x80040154); // REGDB_E_CLASSNOTREG: WinGet no está instalado

    // CLSID: qué clase se pide al servidor de WinGet (los de la versión publicada)
    private static readonly Type? PackageManagerType = ComType("C53A4F16-787E-42A4-B304-29EFFB4BF597");
    private static readonly Type? FindPackagesOptionsType = ComType("572DED96-9C60-4526-8F92-EE7D91D38C1A");
    private static readonly Type? CompositeCatalogOptionsType = ComType("526534B8-7E46-47C8-8416-B1685C327D37");
    private static readonly Type? InstallOptionsType = ComType("1095F097-EB96-453B-B4E6-1613637F3B14");
    private static readonly Type? PackageMatchFilterType = ComType("D02C9DAF-99DC-429C-B503-4E504E4AB000");

    public static PackageManager CreatePackageManager()
    {
        var manager = Create<PackageManager>(PackageManagerType);
        // Deja que las ventanas que abra WinGet (UAC, instaladores) salgan delante de Drydock
        _ = CoAllowSetForegroundWindow(manager, IntPtr.Zero);
        return manager;
    }

    public static FindPackagesOptions CreateFindPackagesOptions() => Create<FindPackagesOptions>(FindPackagesOptionsType);

    public static CreateCompositePackageCatalogOptions CreateCompositeCatalogOptions() =>
        Create<CreateCompositePackageCatalogOptions>(CompositeCatalogOptionsType);

    public static InstallOptions CreateInstallOptions() => Create<InstallOptions>(InstallOptionsType);

    public static PackageMatchFilter CreatePackageMatchFilter() => Create<PackageMatchFilter>(PackageMatchFilterType);

    /// <summary>El error dice que WinGet (App Installer) no está instalado.</summary>
    public static bool IsNotInstalled(Exception exception) => exception.HResult == ClassNotRegistered;

    private static Type? ComType(string classId) => Type.GetTypeFromCLSID(Guid.Parse(classId));

    private static T Create<T>(Type? type)
    {
        if (type is null)
        {
            throw new COMException("WinGet: Windows no conoce la clase pedida.", ClassNotRegistered);
        }

        // 1) El COM de .NET pide el objeto al servidor de WinGet (CoCreateInstance por dentro)
        var instance = Activator.CreateInstance(type)
            ?? throw new COMException("WinGet: el servidor no devolvió ningún objeto.", ClassNotRegistered);

        // 2) C#/WinRT lo envuelve en su clase de C#, pidiéndole la interfaz de esa clase
        var pointer = Marshal.GetIUnknownForObject(instance);
        try
        {
            return MarshalInterface<T>.FromAbi(pointer);
        }
        finally
        {
            Marshal.Release(pointer); // El objeto de C# ya tiene su propia referencia
        }
    }

    [DllImport("ole32.dll", ExactSpelling = true, PreserveSig = true)]
    private static extern int CoAllowSetForegroundWindow([MarshalAs(UnmanagedType.IUnknown)] object unknown, IntPtr reserved);
}
