using AviorCrewMgt.Application.Authorization;
using Xunit;

namespace AviorCrewMgt.Tests;

public class ActiveCrewAccessTests
{
    [Theory]
    [InlineData(5, 1042, true)]
    [InlineData(3, 1043, true)]
    [InlineData(5, 1029, false)]
    [InlineData(3, null, false)]
    public void Global_read_and_selected_principal_edit_are_evaluated_independently(
        int fleetId, int? principalId, bool canEdit)
    {
        ActiveCrewGrant[] grants =
        [
            ActiveCrewGrant.ForAllActiveCrew(CrewAction.Read),
            ActiveCrewGrant.ForScope(
                CrewAction.Edit,
                CrewRecordScope.ForPrincipalsAcrossFleets(1042, 1043))
        ];

        Assert.True(ActiveCrewGrant.Allows(
            grants, CrewAction.Read, fleetId, principalId));

        Assert.Equal(canEdit, ActiveCrewGrant.Allows(
            grants, CrewAction.Edit, fleetId, principalId));
    }

    [Fact]
    public void Fleet_B_query_grant_only_allows_reading_Fleet_B()
    {
        ActiveCrewGrant[] grants =
        [
            ActiveCrewGrant.ForScope(CrewAction.Read, CrewRecordScope.ForWholeFleet(2))
        ];

        Assert.True(ActiveCrewGrant.Allows(grants, CrewAction.Read, 2, null));
        Assert.False(ActiveCrewGrant.Allows(grants, CrewAction.Read, 3, null));
        Assert.False(ActiveCrewGrant.Allows(grants, CrewAction.Edit, 2, null));
    }

    [Theory]
    [InlineData(2, true)]
    [InlineData(3, false)]
    public void Operations_fleet_limits_an_inherited_global_query_grant(
    int crewFleetId, bool expected)
    {
        ActiveCrewGrant[] grants =
        [
            ActiveCrewGrant.ForAllActiveCrew(CrewAction.Read)
        ];

        var allowed = ActiveCrewGrant.Allows(
            grants,
            CrewAction.Read,
            crewFleetId,
            effectivePrincipalId: null,
            accountBoundary: CrewRecordScope.ForWholeFleet(2));

        Assert.Equal(expected, allowed);
    }

    [Fact]
    public void Fleet_boundary_alone_does_not_grant_edit_access()
    {
        ActiveCrewGrant[] grants =
        [
            ActiveCrewGrant.ForAllActiveCrew(CrewAction.Read)
        ];

        var allowed = ActiveCrewGrant.Allows(
            grants,
            CrewAction.Edit,
            crewFleetId: 2,
            effectivePrincipalId: null,
            accountBoundary: CrewRecordScope.ForWholeFleet(2));

        Assert.False(allowed);
    }

    [Theory]
    [InlineData(6, 1031, true)]
    [InlineData(6, 1039, true)]
    [InlineData(6, 99999, false)] // Hypothetical unrelated principal in Fleet F
    [InlineData(6, null, false)]
    [InlineData(2, 1039, true)]   // Principal access follows the ID across fleets
    public void Noatun_query_is_limited_to_its_approved_principal_ids(
    int fleetId, int? principalId, bool expected)
    {
        var boundary = CrewRecordScope.ForPrincipalsAcrossFleets(1031, 1039);
        ActiveCrewGrant[] grants =
        [
            ActiveCrewGrant.ForAllActiveCrew(CrewAction.Read)
        ];

        bool allowed = ActiveCrewGrant.Allows(
            grants, CrewAction.Read, fleetId, principalId, boundary);

        Assert.Equal(expected, allowed);
    }

    [Theory]
    [InlineData(8, true)]
    [InlineData(2, false)]
    public void Edit_grant_alone_allows_opening_profiles_within_its_scope(
        int fleetId, bool expected)
    {
        ActiveCrewGrant[] grants =
        [
            ActiveCrewGrant.ForScope(CrewAction.Edit, CrewRecordScope.ForWholeFleet(8))
        ];

        Assert.Equal(expected,
            ActiveCrewGrant.Allows(grants, CrewAction.Read, fleetId, null));

        Assert.Equal(expected,
            ActiveCrewGrant.Allows(grants, CrewAction.Edit, fleetId, null));
    }

    [Theory]
    [InlineData(8, true)]
    [InlineData(2, false)]
    [InlineData(null, false)]
    public void Create_checks_the_requested_destination_fleet(
    int? destinationFleetId, bool expected)
    {
        ActiveCrewGrant[] grants =
        [
            ActiveCrewGrant.ForScope(CrewAction.Create, CrewRecordScope.ForWholeFleet(8))
        ];

        var allowed = ActiveCrewGrant.Allows(
            grants, CrewAction.Create, destinationFleetId, effectivePrincipalId: null);

        Assert.Equal(expected, allowed);
    }

    [Fact]
    public void Training_read_and_edit_grants_alone_do_not_grant_creation()
    {
        ActiveCrewGrant[] grants =
        [
            ActiveCrewGrant.ForAllActiveCrew(CrewAction.Read),
        ActiveCrewGrant.ForScope(CrewAction.Edit, CrewRecordScope.ForWholeFleet(8))
        ];

        Assert.False(ActiveCrewGrant.Allows(
            grants, CrewAction.Create, crewFleetId: 8, effectivePrincipalId: null));
    }

    [Fact]
    public void Principal_scope_cannot_authorize_creation_of_an_unassigned_crew_member()
    {
        ActiveCrewGrant[] grants =
        [
            ActiveCrewGrant.ForScope(
            CrewAction.Create,
            CrewRecordScope.ForPrincipalsAcrossFleets(1031, 1039))
        ];

        Assert.False(ActiveCrewGrant.Allows(
            grants, CrewAction.Create, crewFleetId: 6, effectivePrincipalId: null));
    }
    [Fact]
    public void Removing_training_edit_preserves_global_read_and_direct_yokohama_edit()
    {
        var trainingRead = ActiveCrewGrant.ForAllActiveCrew(CrewAction.Read);
        var trainingEdit = ActiveCrewGrant.ForScope(
            CrewAction.Edit, CrewRecordScope.ForWholeFleet(8));
        var individualEdit = ActiveCrewGrant.ForScope(
            CrewAction.Edit, CrewRecordScope.ForPrincipalsAcrossFleets(1043));

        ActiveCrewGrant[] before = [trainingRead, trainingEdit, individualEdit];
        ActiveCrewGrant[] after = [trainingRead, individualEdit];

        Assert.True(ActiveCrewGrant.Allows(before, CrewAction.Edit, 8, null));
        Assert.False(ActiveCrewGrant.Allows(after, CrewAction.Edit, 8, null));
        Assert.True(ActiveCrewGrant.Allows(after, CrewAction.Read, 8, null));
        Assert.True(ActiveCrewGrant.Allows(after, CrewAction.Edit, 3, 1043));
        Assert.False(ActiveCrewGrant.Allows(after, CrewAction.Edit, 3, 4));
    }

    [Fact]
    public void Removing_one_of_two_covering_grants_preserves_edit_until_both_are_removed()
    {
        var fleetEdit = ActiveCrewGrant.ForScope(
            CrewAction.Edit, CrewRecordScope.ForWholeFleet(3));
        var principalEdit = ActiveCrewGrant.ForScope(
            CrewAction.Edit, CrewRecordScope.ForPrincipalsAcrossFleets(1043));

        // This Fleet C crew member belongs to Yokohama and satisfies both grants.
        Assert.True(ActiveCrewGrant.Allows(
            [fleetEdit, principalEdit], CrewAction.Edit, 3, 1043));
        Assert.True(ActiveCrewGrant.Allows(
            [principalEdit], CrewAction.Edit, 3, 1043));
        Assert.False(ActiveCrewGrant.Allows(
            [], CrewAction.Edit, 3, 1043));
    }

}