using Drydock.Core.Apps;
using Drydock.Core.Leftovers;
using Drydock.Core.SafePoints;
using Drydock.Core.Tests.Quarantine;

namespace Drydock.Core.Tests.SafePoints;

public class SafePointPlannerTests
{
    private static readonly InstalledApp Acme = new()
    {
        Id = "acme",
        Name = "Acme Player",
        Publisher = "Acme",
        InstallLocation = @"C:\Program Files\Acme Player",
        Source = AppSource.Registry,
        Scope = InstallScope.Machine,
    };

    private static LeftoverCandidate Candidate(LeftoverKind kind, string path, LeftoverLocation location, long? size = null) =>
        new(kind, path, path.Split('\\')[^1], location, size);

    private static SafePointPlan Plan(params LeftoverCandidate[] candidates) =>
        SafePointPlanner.Plan(Acme, candidates, [Acme], QuarantineRulesTests.Folders);

    [Fact]
    public void User_configuration_is_copied()
    {
        var plan = Plan(
            Candidate(LeftoverKind.Folder, @"C:\Users\Ana\AppData\Roaming\Acme Player", LeftoverLocation.AppDataRoaming, 100),
            Candidate(LeftoverKind.RegistryKey, @"HKCU\Software\Acme Player", LeftoverLocation.RegistrySoftware));

        Assert.Equal(2, plan.Copies.Count);
        Assert.Contains(plan.Copies, copy => copy.Kind == SafePointItemKind.Folder);
        Assert.Contains(plan.Copies, copy => copy.Kind == SafePointItemKind.RegistryKey);
        Assert.Equal(100, plan.KnownBytes);
        Assert.Equal(0, plan.SkippedMachineItems);
    }

    [Fact]
    public void Machine_configuration_is_counted_but_not_copied()
    {
        var plan = Plan(
            Candidate(LeftoverKind.Folder, @"C:\ProgramData\Acme Player", LeftoverLocation.ProgramData),
            Candidate(LeftoverKind.RegistryKey, @"HKLM\SOFTWARE\Acme Player", LeftoverLocation.RegistrySoftware));

        Assert.Empty(plan.Copies);
        Assert.Equal(2, plan.SkippedMachineItems);
    }

    [Fact]
    public void The_install_folder_is_not_configuration()
    {
        var plan = Plan(Candidate(LeftoverKind.Folder, @"C:\Program Files\Acme Player", LeftoverLocation.InstallFolder));

        Assert.Empty(plan.Copies);
        Assert.Equal(0, plan.SkippedMachineItems);
    }

    [Fact]
    public void Folders_that_only_look_alike_are_not_copied()
    {
        // «Acme Player Skins» solo se parece: confianza baja, no se guarda
        var plan = Plan(Candidate(LeftoverKind.Folder, @"C:\Users\Ana\AppData\Roaming\Acme Player Skins", LeftoverLocation.AppDataRoaming));

        Assert.Empty(plan.Copies);
    }
}
