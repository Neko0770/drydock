using System.Runtime.InteropServices;
using Microsoft.Management.Deployment;

namespace Drydock.Windows.WinGet;

/// <summary>
/// Crea los objetos de la API COM de WinGet. WinGet es un servidor COM fuera del proceso (lo instala App Installer):
/// en una app sin paquete MSIX como Drydock hay que pedirlos con <c>CoCreateInstance</c> y su CLSID.
/// Drydock nunca se ejecuta como administrador, que es el caso en el que esta forma funciona.
/// </summary>
internal static class WinGetFactory
{
    private const uint ClassContextLocalServer = 0x4;
    private const int ClassNotRegistered = unchecked((int)0x80040154); // REGDB_E_CLASSNOTREG: WinGet no está instalado

    private static readonly Guid UnknownInterface = new("00000000-0000-0000-C000-000000000046");
    private static readonly Guid PackageManagerClass = new("C53A4F16-787E-42A4-B304-29EFFB4BF597");
    private static readonly Guid FindPackagesOptionsClass = new("572DED96-9C60-4526-8F92-EE7D91D38C1A");
    private static readonly Guid CompositeCatalogOptionsClass = new("526534B8-7E46-47C8-8416-B1685C327D37");
    private static readonly Guid InstallOptionsClass = new("1095F097-EB96-453B-B4E6-1613637F3B14");
    private static readonly Guid PackageMatchFilterClass = new("D02C9DAF-99DC-429C-B503-4E504E4AB000");

    public static PackageManager CreatePackageManager() => Create(PackageManagerClass, PackageManager.FromAbi);

    public static FindPackagesOptions CreateFindPackagesOptions() => Create(FindPackagesOptionsClass, FindPackagesOptions.FromAbi);

    public static CreateCompositePackageCatalogOptions CreateCompositeCatalogOptions() =>
        Create(CompositeCatalogOptionsClass, CreateCompositePackageCatalogOptions.FromAbi);

    public static InstallOptions CreateInstallOptions() => Create(InstallOptionsClass, InstallOptions.FromAbi);

    public static PackageMatchFilter CreatePackageMatchFilter() => Create(PackageMatchFilterClass, PackageMatchFilter.FromAbi);

    /// <summary>El error dice que WinGet (App Installer) no está instalado.</summary>
    public static bool IsNotInstalled(Exception exception) => exception.HResult == ClassNotRegistered;

    private static T Create<T>(Guid classId, Func<IntPtr, T> fromAbi)
    {
        var result = CoCreateInstance(ref classId, IntPtr.Zero, ClassContextLocalServer, UnknownInterface, out var pointer);
        Marshal.ThrowExceptionForHR(result);
        try
        {
            return fromAbi(pointer);
        }
        finally
        {
            Marshal.Release(pointer); // El objeto de C# ya tiene su propia referencia
        }
    }

    [DllImport("ole32.dll")]
    private static extern int CoCreateInstance(ref Guid classId, IntPtr outer, uint classContext, in Guid interfaceId, out IntPtr result);
}
