namespace Drydock.Core.Inventory;

/// <summary>Cuál de las tres claves <c>Uninstall</c> del registro contiene una entrada.</summary>
public enum RegistryLocation
{
    /// <summary><c>HKEY_LOCAL_MACHINE</c>, vista de 64 bits: apps para todos los usuarios.</summary>
    MachineNative,

    /// <summary><c>HKEY_LOCAL_MACHINE\...\WOW6432Node</c>: apps de 32 bits para todos los usuarios.</summary>
    MachineWow6432,

    /// <summary><c>HKEY_CURRENT_USER</c>: apps instaladas solo para el usuario actual.</summary>
    CurrentUser,
}
