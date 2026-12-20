using Drydock.Core.Apps;
using Drydock.Core.Inventory;
using Drydock.Windows.Inventory;
using Microsoft.Win32;

namespace Drydock.Windows.Tests.Inventory;

/// <summary>
/// Prueba la lectura real del registro con una clave temporal en HKEY_CURRENT_USER,
/// que se crea en cada test y se borra al terminar. No toca las apps de verdad.
/// </summary>
public sealed class RegistryAppSourceTests : IDisposable
{
    private const string TestsRootPath = @"Software\Drydock.Tests";

    private readonly string _keyPath = $@"{TestsRootPath}\{Guid.NewGuid():N}";

    [Fact]
    public async Task GetInstalledAppsAsync_ReadsTheAppsOfTheKey()
    {
        using (var key = Registry.CurrentUser.CreateSubKey($@"{_keyPath}\ExampleApp"))
        {
            key.SetValue("DisplayName", "Example App");
            key.SetValue("DisplayVersion", "2.1");
            key.SetValue("Publisher", "Example Corp");
            key.SetValue("EstimatedSize", 2_048, RegistryValueKind.DWord);
            key.SetValue("InstallDate", "20240315");
        }

        var apps = await CreateSource().GetInstalledAppsAsync();

        var app = Assert.Single(apps);
        Assert.Equal("registry:HKCU:ExampleApp", app.Id);
        Assert.Equal("Example App", app.Name);
        Assert.Equal("2.1", app.Version);
        Assert.Equal("Example Corp", app.Publisher);
        Assert.Equal(2_048L * 1024, app.EstimatedSizeBytes);
        Assert.Equal(new DateOnly(2024, 3, 15), app.InstallDate);
        Assert.Equal(InstallScope.User, app.Scope);
    }

    [Fact]
    public async Task GetInstalledAppsAsync_SkipsEntriesThatAreNotApps()
    {
        using (var update = Registry.CurrentUser.CreateSubKey($@"{_keyPath}\KB5034441"))
        {
            update.SetValue("DisplayName", "Security Update for Windows");
        }

        using (Registry.CurrentUser.CreateSubKey($@"{_keyPath}\NoName"))
        {
        }

        var apps = await CreateSource().GetInstalledAppsAsync();

        Assert.Empty(apps);
    }

    [Fact]
    public async Task GetInstalledAppsAsync_ReturnsNothing_WhenTheKeyDoesNotExist()
    {
        var apps = await CreateSource().GetInstalledAppsAsync();

        Assert.Empty(apps);
    }

    public void Dispose()
    {
        Registry.CurrentUser.DeleteSubKeyTree(_keyPath, throwOnMissingSubKey: false);

        // Si no quedan otras pruebas en marcha, no dejamos ni la carpeta de pruebas
        using var root = Registry.CurrentUser.OpenSubKey(TestsRootPath);
        if (root is { SubKeyCount: 0, ValueCount: 0 })
        {
            Registry.CurrentUser.DeleteSubKey(TestsRootPath, throwOnMissingSubKey: false);
        }
    }

    private RegistryAppSource CreateSource() =>
        new([new RegistryAppSource.UninstallKey(RegistryHive.CurrentUser, RegistryView.Default, RegistryLocation.CurrentUser, _keyPath)]);
}
