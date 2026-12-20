using System.Globalization;

namespace Drydock.Core.Text;

/// <summary>Convierte un número de bytes en un texto legible: "512 B", "1,5 MB", "120 GB".</summary>
public static class ByteSizeFormatter
{
    // Como el Explorador de Windows: 1 KB = 1024 bytes
    private static readonly string[] Units = ["B", "KB", "MB", "GB", "TB", "PB"];

    public static string Format(long bytes, CultureInfo culture)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(bytes);
        ArgumentNullException.ThrowIfNull(culture);

        if (bytes < 1024)
        {
            return string.Create(culture, $"{bytes} B");
        }

        double value = bytes;
        var unit = 0;
        while (value >= 1024 && unit < Units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        // Un decimal mientras ayude ("1,5 GB"); a partir de 100, sin decimales ("120 GB")
        var number = value.ToString(value < 100 ? "0.#" : "0", culture);
        return $"{number} {Units[unit]}";
    }
}
