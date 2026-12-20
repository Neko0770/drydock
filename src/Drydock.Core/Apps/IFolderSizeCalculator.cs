namespace Drydock.Core.Apps;

/// <summary>Calcula lo que ocupa de verdad una carpeta.</summary>
public interface IFolderSizeCalculator
{
    /// <summary>Suma el tamaño de todos los archivos de la carpeta y sus subcarpetas. Devuelve <c>null</c> si la carpeta no existe.</summary>
    Task<long?> CalculateAsync(string folderPath, CancellationToken cancellationToken = default);
}
