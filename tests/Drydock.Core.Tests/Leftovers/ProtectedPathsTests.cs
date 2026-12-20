using Drydock.Core.Leftovers;

namespace Drydock.Core.Tests.Leftovers;

public class ProtectedPathsTests
{
    private static readonly KnownFolders Folders = new()
    {
        Windows = @"C:\Windows",
        ProgramFiles = @"C:\Program Files",
        ProgramFilesX86 = @"C:\Program Files (x86)",
        ProgramData = @"C:\ProgramData",
        UserProfile = @"C:\Users\Ana",
        AppDataRoaming = @"C:\Users\Ana\AppData\Roaming",
        AppDataLocal = @"C:\Users\Ana\AppData\Local",
        UserLibraries = [@"C:\Users\Ana\Documents", @"C:\Users\Ana\Desktop"],
    };

    [Theory]
    [InlineData(@"C:\")]
    [InlineData(@"D:")]
    [InlineData(@"C:\Windows")]
    [InlineData(@"c:/windows/system32/drivers")]
    [InlineData(@"C:\Program Files")]
    [InlineData(@"C:\Program Files\")]
    [InlineData(@"C:\Program Files\Common Files\Algo")]
    [InlineData(@"C:\Program Files (x86)\WindowsApps")]
    [InlineData(@"C:\ProgramData")]
    [InlineData(@"C:\Users")]
    [InlineData(@"C:\Users\Ana")]
    [InlineData(@"C:\Users\Ana\AppData\Roaming")]
    [InlineData(@"C:\Users\Ana\Documents")]
    [InlineData(@"C:\Program Files\App\..\..\Windows")]
    [InlineData(@"App\carpeta")]
    [InlineData("")]
    [InlineData(null)]
    public void Windows_and_the_important_folders_are_protected(string? path)
    {
        Assert.True(ProtectedPaths.IsProtectedPath(path, Folders));
    }

    [Theory]
    [InlineData(@"C:\Program Files\Mi App")]
    [InlineData(@"C:\Program Files (x86)\Editor\Mi App\datos.dat")]
    [InlineData(@"C:\ProgramData\Mi App")]
    [InlineData(@"C:\Users\Ana\AppData\Roaming\Mi App")]
    [InlineData(@"C:\Users\Ana\Documents\Mi App")]
    [InlineData(@"D:\Juegos\Mi Juego")]
    public void Folders_of_an_app_are_not_protected(string path)
    {
        Assert.False(ProtectedPaths.IsProtectedPath(path, Folders));
    }

    [Theory]
    [InlineData(@"HKLM\SOFTWARE")]
    [InlineData(@"HKEY_CURRENT_USER\Software")]
    [InlineData(@"HKLM\SOFTWARE\Microsoft")]
    [InlineData(@"HKLM\SOFTWARE\Classes")]
    [InlineData(@"HKLM\SYSTEM\CurrentControlSet\Services\Algo")]
    [InlineData(@"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Run")]
    [InlineData(@"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")]
    [InlineData(@"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\App\Sub")]
    [InlineData(@"HKCR\.txt")]
    [InlineData(@"HKLM\SOFTWARE\\Doble")]
    [InlineData("")]
    public void System_and_container_keys_are_protected(string key)
    {
        Assert.True(ProtectedPaths.IsProtectedRegistryKey(key));
    }

    [Theory]
    [InlineData(@"HKLM\SOFTWARE\Mi Editor\Mi App")]
    [InlineData(@"HKCU\Software\Mi App")]
    [InlineData(@"HKLM\SOFTWARE\WOW6432Node\Mi Editor")]
    [InlineData(@"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{12345678-1234-1234-1234-123456789012}")]
    [InlineData(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Uninstall\Mi App")]
    public void Keys_of_an_app_are_not_protected(string key)
    {
        Assert.False(ProtectedPaths.IsProtectedRegistryKey(key));
    }
}
