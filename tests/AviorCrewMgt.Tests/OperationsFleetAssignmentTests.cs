using AviorCrewMgt.Application.Authorization;
using Xunit;

namespace AviorCrewMgt.Tests;

public class OperationsFleetAssignmentTests
{
    [Fact]
    public void No_operations_membership_leaves_other_grants_eligible()
    {
        var result = OperationsFleetAssignment.FromMemberships([]);

        Assert.IsType<OperationsFleetAssignment.None>(result);
    }

    [Fact]
    public void One_resolved_membership_identifies_the_boundary_fleet()
    {
        var result = OperationsFleetAssignment.FromMemberships([2]);

        var assigned = Assert.IsType<OperationsFleetAssignment.Assigned>(result);
        Assert.Equal(2, assigned.FleetId);
    }

    [Fact]
    public void Membership_with_a_missing_fleet_is_invalid()
    {
        var result = OperationsFleetAssignment.FromMemberships([null]);

        Assert.IsType<OperationsFleetAssignment.Invalid>(result);
    }

    [Fact]
    public void Two_operations_memberships_are_invalid()
    {
        var result = OperationsFleetAssignment.FromMemberships([2, 3]);

        Assert.IsType<OperationsFleetAssignment.Invalid>(result);
    }
}