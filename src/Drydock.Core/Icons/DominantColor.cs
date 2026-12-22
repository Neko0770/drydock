namespace Drydock.Core.Icons;

/// <summary>Un color sin transparencia.</summary>
public readonly record struct RgbColor(byte R, byte G, byte B);

/// <summary>
/// El color principal de un icono, para pintar el fondo de su tarjeta. Cuentan más los píxeles con color
/// (los grises, blancos y negros casi no cuentan) y no cuentan los transparentes.
/// </summary>
public static class DominantColor
{
    /// <summary>
    /// Calcula el color de unos píxeles en formato BGRA (4 bytes por píxel).
    /// <c>null</c> si no hay ningún píxel visible.
    /// </summary>
    public static RgbColor? FromBgra(ReadOnlySpan<byte> pixels)
    {
        double r = 0, g = 0, b = 0, weight = 0;
        double plainR = 0, plainG = 0, plainB = 0, plainCount = 0;
        for (var i = 0; i + 3 < pixels.Length; i += 4)
        {
            var alpha = pixels[i + 3];
            if (alpha < 128)
            {
                continue;
            }

            int blue = pixels[i], green = pixels[i + 1], red = pixels[i + 2];
            plainR += red;
            plainG += green;
            plainB += blue;
            plainCount++;

            var max = Math.Max(red, Math.Max(green, blue));
            var min = Math.Min(red, Math.Min(green, blue));
            var saturation = max == 0 ? 0 : (max - min) / (double)max;
            var pixelWeight = saturation * saturation * (max / 255d);
            r += red * pixelWeight;
            g += green * pixelWeight;
            b += blue * pixelWeight;
            weight += pixelWeight;
        }

        if (plainCount == 0)
        {
            return null;
        }

        // Un icono casi sin color (gris, blanco y negro): se usa la media tal cual
        return weight > plainCount * 0.02
            ? new RgbColor(ToByte(r / weight), ToByte(g / weight), ToByte(b / weight))
            : new RgbColor(ToByte(plainR / plainCount), ToByte(plainG / plainCount), ToByte(plainB / plainCount));
    }

    private static byte ToByte(double value) => (byte)Math.Clamp(Math.Round(value), 0, 255);
}
