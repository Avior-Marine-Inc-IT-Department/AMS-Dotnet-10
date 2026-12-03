using AviorCrewMgt.Application.Authorization;
using Xunit;

namespace AviorCrewMgt.Tests;

public class CrewReadGrantTests
{
    [Theory]
    [InlineData(5, 1042, true)]
    [InlineData(5, 1037, true)]
    [InlineData(5, 1029, false)]
    [InlineData(5, null, false)]
    [InlineData(3, 1037, false)]
    [InlineData(null, 1042, false)]
    public void Boomsma_requires_fleet_E_and_a_granted_principal(
        int? crewFleetId, int? effectivePrincipalId, bool expected)
    {
        var grant = CrewRecordScope.ForPrincipals(5, 1042, 1037);

        Assert.Equal(expected, grant.Covers(crewFleetId, effectivePrincipalId));
    }

    [Theory]
    [InlineData(3, 1043, true)]
    [InlineData(3, 4, false)]
    public void Yokohama_requires_its_own_principal(
        int crewFleetId, int effectivePrincipalId, bool expected)
    {
        var grant = CrewRecordScope.ForPrincipals(3, 1043);

        Assert.Equal(expected, grant.Covers(crewFleetId, effectivePrincipalId));
    }

    [Fact]
    public void Whole_fleet_access_includes_unassigned_crew_in_that_fleet()
    {
        var grant = CrewRecordScope.ForWholeFleet(6);

        Assert.True(grant.Covers(6, null));
        Assert.False(grant.Covers(7, null));
    }

    [Fact]
    public void Additional_grant_keeps_each_principal_paired_with_its_fleet()
    {
        CrewRecordScope[] grants =
        [
            CrewRecordScope.ForPrincipals(5, 1042, 1037),
            CrewRecordScope.ForPrincipals(90, 9001) // Fictional future assignment
        ];

        Assert.True(CrewRecordScope.AnyCovers(grants, 90, 9001));
        Assert.True(CrewRecordScope.AnyCovers(grants, 5, 1042));
        Assert.False(CrewRecordScope.AnyCovers(grants, 5, 9001));
        Assert.False(CrewRecordScope.AnyCovers(grants, 90, 1042));
    }

    [Fact]
    public void Empty_grant_collection_gives_no_access()
    {
        Assert.False(CrewRecordScope.AnyCovers([], 5, 1042));
    }

    [Fact]
    public void Principal_specific_grant_requires_at_least_one_id()
    {
        Assert.Throws<System.ArgumentException>(
            () => CrewRecordScope.ForPrincipals(5));
    }

    [Theory]
    [InlineData(5, 1042, true)]
    [InlineData(3, 1043, true)]
    [InlineData(3, 1042, true)]
    [InlineData(5, 1029, false)]
    [InlineData(3, 4, false)]
    [InlineData(5, null, false)]
    public void Principal_only_grant_follows_selected_principals_across_fleets(
    int crewFleetId, int? effectivePrincipalId, bool expected)
    {
        var grant = CrewRecordScope.ForPrincipalsAcrossFleets(1042, 1043);

        Assert.Equal(expected, grant.Covers(crewFleetId, effectivePrincipalId));
    }
}