using AviorCrewMgt.Application.Authorization;
using Xunit;

namespace AviorCrewMgt.Tests;

public class RevokedPrincipalBoundaryTests
{
    [Fact]
    public void Removing_last_principal_blocks_inherited_query()
    {
        ActiveCrewGrant[] grants = [ActiveCrewGrant.ForAllActiveCrew(CrewAction.Read)];
        var before = CrewRecordScope.ForPrincipalsAcrossFleets(1031);

        Assert.True(ActiveCrewGrant.Allows(grants, CrewAction.Read, 6, 1031, before));
        Assert.False(ActiveCrewGrant.Allows(grants, CrewAction.Read, 6, 1031, CrewRecordScope.NoCrew));
    }
}
