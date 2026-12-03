using AviorCrewMgt.Application.Authorization;
using Xunit;

namespace AviorCrewMgt.Tests;

public class CrewListScopeTests
{
    [Theory]
    [InlineData(null)]
    [InlineData(3)]
    public void SuperAdmin_sees_all_crew_even_with_a_fleet(int? fleetId)
    {
        var scope = CrewListScope.FromSuperAdminOrOperations(true, fleetId);

        Assert.IsType<CrewListScope.AllCrew>(scope);
    }

    [Fact]
    public void Fleet_C_operator_gets_active_crew_in_fleet_3()
    {
        var scope = CrewListScope.FromSuperAdminOrOperations(false, 3);

        var fleetScope = Assert.IsType<CrewListScope.ActiveCrewInFleet>(scope);
        Assert.Equal(3, fleetScope.FleetId);
    }

    [Fact]
    public void Missing_fleet_grants_no_operations_access()
    {
        var scope = CrewListScope.FromSuperAdminOrOperations(false, null);

        Assert.Null(scope);
    }
}