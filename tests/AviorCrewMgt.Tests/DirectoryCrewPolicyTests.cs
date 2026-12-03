using AviorCrewMgt.Application.Authorization;
using Xunit;

namespace AviorCrewMgt.Tests;

public sealed class DirectoryCrewPolicyTests
{
    [Fact]
    public void Principal_membership_limits_query_to_approved_registry_ids()
    {
        var result = DirectoryCrewPolicy.Resolve(new OperationsFleetAssignment.None(), ["Query","Noatun"], null);
        var scope = Assert.IsType<CrewListScope.ForPrincipals>(result);
        Assert.Equal(new[] {1031,1039}, scope.Selection.PrincipalIds);
    }

    [Fact]
    public void Empty_individual_boundary_denies_even_with_training_access()
    {
        Assert.Null(DirectoryCrewPolicy.Resolve(new OperationsFleetAssignment.None(), ["Training"], []));
    }

    [Fact]
    public void Principal_selection_intersects_operator_fleet()
    {
        var result = DirectoryCrewPolicy.Resolve(new OperationsFleetAssignment.Assigned(2), ["Query"], [1043]);
        Assert.Equal(2, Assert.IsType<CrewListScope.ForPrincipals>(result).Selection.FleetId);
    }

    [Fact]
    public void Invalid_operations_membership_denies_global_query()
    {
        Assert.Null(DirectoryCrewPolicy.Resolve(new OperationsFleetAssignment.Invalid(), ["Query"], null));
    }

    [Fact]
    public void Training_reads_active_crew_and_unknown_role_grants_nothing()
    {
        var none = new OperationsFleetAssignment.None();
        Assert.IsType<CrewListScope.ActiveCrewAcrossFleets>(DirectoryCrewPolicy.Resolve(none, ["Training"], null));
        Assert.Null(DirectoryCrewPolicy.Resolve(none, ["Future role"], null));
    }
}
