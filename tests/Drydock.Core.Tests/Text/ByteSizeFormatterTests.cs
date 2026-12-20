using System.Globalization;
using Drydock.Core.Text;

namespace Drydock.Core.Tests.Text;

public class ByteSizeFormatterTests
{
    [Theory]
    [InlineData(0L, "0 B")]
    [InlineData(1_023L, "1023 B")]
    [InlineData(1_024L, "1 KB")]
    [InlineData(1_536L, "1.5 KB")]
    [InlineData(10_747_904L, "10.3 MB")]
    [InlineData(157_286_400L, "150 MB")]
    [InlineData(1_610_612_736L, "1.5 GB")]
    [InlineData(2_199_023_255_552L, "2 TB")]
    public void Format_UsesTheRightUnit(long bytes, string expected)
    {
        Assert.Equal(expected, ByteSizeFormatter.Format(bytes, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Format_UsesTheDecimalSeparatorOfTheLanguage()
    {
        Assert.Equal("1,5 GB", ByteSizeFormatter.Format(1_610_612_736L, CultureInfo.GetCultureInfo("es-ES")));
    }

    [Fact]
    public void Format_RejectsNegativeSizes()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ByteSizeFormatter.Format(-1, CultureInfo.InvariantCulture));
    }
}
