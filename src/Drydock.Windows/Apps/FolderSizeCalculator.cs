using Drydock.Core.Apps;

namespace Drydock.Windows.Apps;

/// <summary>Calcula lo que ocupa de verdad una carpeta, sumando todos sus archivos.</summary>
public sealed class FolderSizeCalculator : IFolderSizeCalculator
{
    public Task<long?> CalculateAsync(string folderPath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folderPath);
        return Task.Run(() => Calculate(folderPath, cancellationToken), cancellationToken);
    }

    private static long? Calculate(string folderPath, CancellationToken cancellationToken)
    {
        var folder = new DirectoryInfo(folderPath);
        if (!folder.Exists)
        {
            return null;
        }

        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            // Carpetas sin permiso: se saltan en lugar de parar todo el cálculo
            IgnoreInaccessible = true,
            // Por defecto .NET se salta los archivos ocultos y de sistema, pero también ocupan: aquí cuentan.
            // Los enlaces y puntos de montaje no se siguen, para no contar dos veces ni entrar en bucles.
            AttributesToSkip = FileAttributes.ReparsePoint,
        };

        long total = 0;
        foreach (var file in folder.EnumerateFiles("*", options))
        {
            cancellationToken.ThrowIfCancellationRequested();
            total += file.Length; // El tamaño ya viene con la enumeración: no hace falta abrir el archivo
        }

        return total;
    }
}
