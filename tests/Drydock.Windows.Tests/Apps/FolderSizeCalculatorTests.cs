using Drydock.Windows.Apps;

namespace Drydock.Windows.Tests.Apps;

/// <summary>Prueba el cálculo con una carpeta temporal que se crea y se borra en cada test.</summary>
public sealed class FolderSizeCalculatorTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "Drydock.Tests", Guid.NewGuid().ToString("N"));

    public FolderSizeCalculatorTests()
    {
        Directory.CreateDirectory(_folder);
    }

    [Fact]
    public async Task CalculateAsync_AddsUpEveryFile_IncludingSubfoldersAndHiddenFiles()
    {
        CreateFile("a.bin", 100);
        CreateFile(Path.Combine("sub", "b.bin"), 250);
        var hidden = CreateFile("hidden.bin", 50);
        File.SetAttributes(hidden, FileAttributes.Hidden);

        var size = await new FolderSizeCalculator().CalculateAsync(_folder);

        Assert.Equal(400L, size);
    }

    [Fact]
    public async Task CalculateAsync_ReturnsZero_ForAnEmptyFolder()
    {
        var size = await new FolderSizeCalculator().CalculateAsync(_folder);

        Assert.Equal(0L, size);
    }

    [Fact]
    public async Task CalculateAsync_ReturnsNull_WhenTheFolderDoesNotExist()
    {
        var size = await new FolderSizeCalculator().CalculateAsync(Path.Combine(_folder, "missing"));

        Assert.Null(size);
    }

    [Fact]
    public async Task CalculateAsync_StopsWhenCancelled()
    {
        CreateFile("a.bin", 100);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new FolderSizeCalculator().CalculateAsync(_folder, cancellation.Token));
    }

    public void Dispose()
    {
        foreach (var file in Directory.EnumerateFiles(_folder, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal); // Un archivo oculto o de solo lectura también se tiene que poder borrar
        }

        Directory.Delete(_folder, recursive: true);
    }

    private string CreateFile(string relativePath, int sizeInBytes)
    {
        var path = Path.Combine(_folder, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path) ?? _folder);
        File.WriteAllBytes(path, new byte[sizeInBytes]);
        return path;
    }
}
