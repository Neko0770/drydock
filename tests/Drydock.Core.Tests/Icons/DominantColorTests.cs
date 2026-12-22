using Drydock.Core.Icons;

namespace Drydock.Core.Tests.Icons;

public class DominantColorTests
{
    // Píxeles en BGRA
    private static byte[] Pixels(params (byte R, byte G, byte B, byte A)[] colors) =>
        colors.SelectMany(color => new[] { color.B, color.G, color.R, color.A }).ToArray();

    [Fact]
    public void The_coloured_part_wins_over_white_and_black()
    {
        var pixels = Pixels((255, 255, 255, 255), (0, 0, 0, 255), (255, 255, 255, 255), (245, 158, 11, 255));

        Assert.Equal(new RgbColor(245, 158, 11), DominantColor.FromBgra(pixels));
    }

    [Fact]
    public void Transparent_pixels_do_not_count()
    {
        var pixels = Pixels((255, 0, 0, 0), (0, 0, 255, 255));

        Assert.Equal(new RgbColor(0, 0, 255), DominantColor.FromBgra(pixels));
    }

    [Fact]
    public void A_grey_icon_keeps_its_grey() =>
        Assert.Equal(new RgbColor(100, 100, 100), DominantColor.FromBgra(Pixels((100, 100, 100, 255))));

    [Fact]
    public void An_empty_icon_has_no_colour() =>
        Assert.Null(DominantColor.FromBgra(Pixels((10, 20, 30, 0))));
}
