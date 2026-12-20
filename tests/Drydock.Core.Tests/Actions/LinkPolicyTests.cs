using Drydock.Core.Apps;

namespace Drydock.Core.Tests.Actions;

public class LinkPolicyTests
{
    [Theory]
    [InlineData("https://github.com/Neko0770/drydock/releases", true)]
    [InlineData("http://example.com/notes", true)]
    [InlineData("ms-windows-store://pdp/?productid=9NBLGGH4NNS1", true)]
    [InlineData("file:///C:/Windows/System32/cmd.exe", false)]
    [InlineData("C:\\Windows\\notepad.exe", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Only_web_pages_and_the_store_are_safe(string? uri, bool expected)
    {
        Assert.Equal(expected, LinkPolicy.IsSafe(uri));
    }
}
