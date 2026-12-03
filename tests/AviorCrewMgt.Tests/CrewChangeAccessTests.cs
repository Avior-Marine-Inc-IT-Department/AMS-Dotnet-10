using AviorCrewMgt.Application.Authorization;
using Xunit;

namespace AviorCrewMgt.Tests;

public class CrewChangeAccessTests
{
    [Theory]
    [InlineData(8, true)]
    [InlineData(2, false)]
    public void Editor_can_deactivate_only_within_edit_scope(
        int fleetId, bool expected)
    {
        var canEdit = ActiveCrewGrant.Allows(
            [ActiveCrewGrant.ForScope(CrewAction.Edit, CrewRecordScope.ForWholeFleet(8))],
            CrewAction.Edit, fleetId, null);

        Assert.Equal(expected, CrewChangeAccess.Allows(
            CrewChange.Deactivate, isSuperAdmin: false, canEditActiveCrew: canEdit));
    }

    [Theory]
    [InlineData(CrewChange.Reactivate)]
    [InlineData(CrewChange.TransferFleet)]
    public void Edit_permission_alone_cannot_authorize_admin_changes(CrewChange change)
    {
        Assert.False(CrewChangeAccess.Allows(
            change, isSuperAdmin: false, canEditActiveCrew: true));
    }

    [Theory]
    [InlineData(CrewChange.Deactivate)]
    [InlineData(CrewChange.Reactivate)]
    [InlineData(CrewChange.TransferFleet)]
    public void SuperAdmin_can_authorize_all_three_changes(CrewChange change)
    {
        Assert.True(CrewChangeAccess.Allows(
            change, isSuperAdmin: true, canEditActiveCrew: false));
    }
}