using AviorCrewMgt.Application.Authorization;
using Xunit;

namespace AviorCrewMgt.Tests;

public class InactiveCrewProfileAccessTests
{
    [Fact]
    public void Admin_can_open_an_inactive_crew_profile()
    {
        Assert.True(CrewProfileAccess.CanOpenInactiveProfile(isAdmin: true));
    }

    [Fact]
    public void Non_admin_cannot_open_an_inactive_crew_profile()
    {
        Assert.False(CrewProfileAccess.CanOpenInactiveProfile(isAdmin: false));
    }
}