using Drydock.Core.Updates;

namespace Drydock.Core.Tests.Updates;

public class UpdateCautionTests
{
    private static PackageUpdate Update(string id, string? installed, string available) => new()
    {
        PackageId = id,
        CatalogName = "winget",
        Name = id,
        InstalledVersion = installed,
        AvailableVersion = available,
    };

    [Theory]
    [InlineData("7zip.7zip", "24.08", "26.00", UpdateCautionKind.MajorVersion)]
    [InlineData("7zip.7zip", "24.08", "24.09", UpdateCautionKind.None)]
    [InlineData("Python.Python.3.13", "3.13.3", "3.13.5", UpdateCautionKind.None)]
    [InlineData("Python.Python.3", "3.12.8", "3.13.1", UpdateCautionKind.RuntimeBranch)]
    [InlineData("PostgreSQL.PostgreSQL.16", "16.4", "16.6", UpdateCautionKind.None)]
    [InlineData("PostgreSQL.PostgreSQL", "16.6", "17.2", UpdateCautionKind.MajorVersion)]
    [InlineData("Oracle.MySQL", "8.0.40", "8.4.3", UpdateCautionKind.RuntimeBranch)]
    [InlineData("EclipseAdoptium.Temurin.21.JDK", "21.0.4.7", "21.0.5.11", UpdateCautionKind.None)]
    [InlineData("Oracle.JavaRuntimeEnvironment", "8.0.4310.10", "8.0.4510.10", UpdateCautionKind.None)]
    [InlineData("OpenJS.NodeJS", "20.11.0", "22.1.0", UpdateCautionKind.MajorVersion)]
    [InlineData("Mozilla.Firefox", "133.0", "133.1", UpdateCautionKind.None)]
    public void Big_jumps_need_a_look(string id, string installed, string available, UpdateCautionKind expected) =>
        Assert.Equal(expected, UpdateCaution.Assess(Update(id, installed, available)));

    [Fact]
    public void Without_the_installed_version_it_is_not_flagged() =>
        Assert.Equal(UpdateCautionKind.None, UpdateCaution.Assess(Update("Python.Python.3", null, "3.13.1")));

    [Fact]
    public void Update_all_leaves_out_the_risky_ones()
    {
        var updates = new[] { Update("A", "1.0", "1.1"), Update("B", "1.0", "2.0") };

        Assert.Equal(new[] { "A" }, UpdateCaution.Safe(updates).Select(update => update.PackageId));
    }
}
