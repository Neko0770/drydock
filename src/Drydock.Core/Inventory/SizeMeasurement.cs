namespace Drydock.Core.Inventory;

/// <summary>Decide si merece la pena calcular el tamaño real de la carpeta de una app.</summary>
public static class SizeMeasurement
{
    /// <summary>
    /// Algunas entradas del registro dicen que la app está en <c>C:\</c> o en la carpeta de Windows.
    /// Sumar eso tardaría muchísimo y no sería el tamaño de la app, así que se salta.
    /// </summary>
    /// <param name="folder">Carpeta de la app.</param>
    /// <param name="windowsFolder">Carpeta de Windows (normalmente <c>C:\Windows</c>).</param>
    public static bool IsWorthMeasuring(string? folder, string? windowsFolder)
    {
        if (string.IsNullOrWhiteSpace(folder))
        {
            return false;
        }

        var path = folder.Trim().TrimEnd('\\', '/');
        if (path.Length <= 2)
        {
            return false; // Una unidad entera ("C:\" o "C:")
        }

        if (string.IsNullOrWhiteSpace(windowsFolder))
        {
            return true;
        }

        var windows = windowsFolder.Trim().TrimEnd('\\', '/');
        var isInsideWindows = path.Equals(windows, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(windows + "\\", StringComparison.OrdinalIgnoreCase);
        return !isInsideWindows;
    }
}
