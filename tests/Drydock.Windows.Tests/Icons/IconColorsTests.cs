using System.Drawing;
using System.Drawing.Imaging;
using Drydock.Core.Icons;
using Drydock.Windows.Icons;

namespace Drydock.Windows.Tests.Icons;

public class IconColorsTests
{
    [Fact]
    public void Reads_the_colour_of_a_png()
    {
        using var bitmap = new Bitmap(4, 4, PixelFormat.Format32bppArgb);
        for (var x = 0; x < 4; x++)
        {
            for (var y = 0; y < 4; y++)
            {
                bitmap.SetPixel(x, y, x < 2 ? Color.FromArgb(255, 245, 158, 11) : Color.Transparent);
            }
        }

        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);

        Assert.Equal(new RgbColor(245, 158, 11), IconColors.FromPng(stream.ToArray()));
    }

    [Fact]
    public void A_broken_png_has_no_colour() => Assert.Null(IconColors.FromPng([1, 2, 3]));
}
