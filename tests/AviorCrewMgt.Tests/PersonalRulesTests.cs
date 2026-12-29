using AviorCrewMgt.Application.Authorization;
using AviorCrewMgt.Application.Crewing.Writes;
using F = AviorCrewMgt.Application.Crewing.Writes.CrewChangedField;

namespace AviorCrewMgt.Tests;

public class PersonalRulesTests
{
    [Theory]
    [InlineData(F.SRNnumber, "0123456789", true)]
    [InlineData(F.SRNnumber, "12345", false)]
    [InlineData(F.SSS, "******1234", false)]
    [InlineData(F.PhilHealth, "••••••••1234", false)]
    [InlineData(F.EmailAddress, "bad", false)]
    [InlineData(F.ContactNumber, null, false)]
    [InlineData(F.Availability, null, true)]
    [InlineData(F.Bday, "2001-02-29", false)]
    [InlineData(F.Bday, "2030-01-01", false)]
    [InlineData(F.Bday, "2000-02-29", true)]
    [InlineData(F.CrewStatus, "NEW CREW", true)]
    [InlineData(F.CivilStatus, "unknown", false)]
    public void Validate_explicit_inputs(F field, string? input, bool valid)
    {
        Assert.Equal(valid, PersonalRules.Parse(field, input, false, new(2026, 1, 1), out _));
    }

    [Fact]
    public void Stored_status_and_role_limit_changes()
    {
        var state = new CrewWriteState(new(new CrewListScope.ActiveCrewInFleet(2), false),
            new(1, "ACTIVE", 2, 3), CrewVersion.FromDatabase(new byte[8]), null, null, false);
        Assert.True(PersonalRules.Allowed(state, "NOT ASSIGNED", F.RankID));
        Assert.False(PersonalRules.Allowed(state, "ASSIGNED", F.RankID));
        Assert.False(PersonalRules.Allowed(state, "NOT ASSIGNED", F.FleetID));
        Assert.False(PersonalRules.Allowed(state, "ON-BOARD", F.SeaCrewNumber));
        Assert.False(PersonalRules.Allowed(state with { HasNre = true }, "ON-VACATION", F.Remarks));
        state = state with { Access = new(new CrewListScope.AllCrew(), false) };
        Assert.True(PersonalRules.Allowed(state, "ON-VACATION", F.FleetID));
        Assert.False(PersonalRules.Allowed(state, "ON-BOARD", F.LastName));
        Assert.False(PersonalRules.Allowed(state, "ON-VACATION", F.Age));
        Assert.False(PersonalRules.Allowed(state, "ON-VACATION", (F)999));
    }
}
