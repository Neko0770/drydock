using Drydock.Core.SelfUpdate;

namespace Drydock.Core.Tests.SelfUpdate;

public class SelfUpdateRulesTests
{
    [Theory]
    [InlineData("Arreglo de seguridad.\n\n<!-- drydock:obligatoria -->", true)]
    [InlineData("<!-- DRYDOCK:OBLIGATORIA -->", true)]
    [InlineData("Novedades: tarjetas nuevas.", false)]
    [InlineData(null, false)]
    public void The_marker_in_the_notes_makes_it_mandatory(string? notes, bool mandatory) =>
        Assert.Equal(mandatory, SelfUpdateRules.IsMandatory(notes));

    [Theory]
    [InlineData(true, false, SelfUpdateAction.InstallInBackground)]
    [InlineData(false, false, SelfUpdateAction.Ask)]
    [InlineData(false, true, SelfUpdateAction.InstallInBackground)]
    [InlineData(true, true, SelfUpdateAction.InstallInBackground)]
    public void Only_asks_when_it_is_not_automatic_nor_mandatory(bool autoUpdate, bool mandatory, SelfUpdateAction expected) =>
        Assert.Equal(expected, SelfUpdateRules.Decide(autoUpdate, new SelfUpdateInfo("0.2.0", null, mandatory)));
}
