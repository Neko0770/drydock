using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Drydock.Core.Icons;

namespace Drydock.Windows.Icons;

/// <summary>Lee los píxeles de un icono en PNG y saca su color principal (el cálculo está en Core, <see cref="DominantColor"/>).</summary>
public static class IconColors
{
    public static RgbColor? FromPng(byte[] png)
    {
        ArgumentNullException.ThrowIfNull(png);
        try
        {
            using var stream = new MemoryStream(png);
            using var bitmap = new Bitmap(stream);
            var area = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
            var data = bitmap.LockBits(area, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb); // En memoria: B, G, R, A
            try
            {
                var pixels = new byte[data.Stride * data.Height];
                Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
                return DominantColor.FromBgra(pixels);
            }
            finally
            {
                bitmap.UnlockBits(data);
            }
        }
        catch (Exception exception) when (exception is ArgumentException or ExternalException)
        {
            return null;
        }
    }
}
