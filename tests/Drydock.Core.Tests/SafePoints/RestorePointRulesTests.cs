using Drydock.Core.SafePoints;

namespace Drydock.Core.Tests.SafePoints;

public class RestorePointRulesTests
{
    [Theory]
    [InlineData("Drydock: antes de desinstalar 3 apps", "Drydock: antes de desinstalar 3 apps")]
    [InlineData("x'; Remove-Item C:\\ -Recurse; '", "x Remove-Item C: -Recurse")]
    [InlineData("", "Drydock")]
    [InlineData(null, "Drydock")]
    public void Descriptions_only_keep_safe_characters(string? description, string expected) =>
        Assert.Equal(expected, RestorePointRules.CleanDescription(description));

    [Fact]
    public void Long_descriptions_are_cut() =>
        Assert.Equal(RestorePointRules.MaxDescriptionLength, RestorePointRules.CleanDescription(new string('a', 200)).Length);
}
