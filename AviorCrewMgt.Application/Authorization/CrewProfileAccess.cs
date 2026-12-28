namespace AviorCrewMgt.Application.Authorization;

using AviorCrewMgt.Application.Crewing;

public static class CrewProfileAccess
{
    // Only an Operations assignment supplies a fleet boundary to a principal scope.
    public static bool CanRevealAllotmentAccount(CrewListScope scope) => scope is
        CrewListScope.AllCrew or CrewListScope.ActiveCrewInFleet { FleetId: > 0 } or
        CrewListScope.ForPrincipals { Selection.FleetId: > 0 };

    public static bool CanReadGovernmentNumbers(CrewListScope scope) => scope is CrewListScope.AllCrew;

    public static bool CanRead(CrewListScope? scope, CrewProfileTarget target)
    {
        if (!string.Equals(target.EmploymentStatus, "ACTIVE", StringComparison.OrdinalIgnoreCase))
            return CanOpenInactiveProfile(scope is CrewListScope.AllCrew);

        if (scope is CrewListScope.AllCrew) return true;
        if (target.FleetId is not int fleetId) return false;

        return scope switch
        {
            CrewListScope.ActiveCrewAcrossFleets => true,
            CrewListScope.ActiveCrewInFleet fleet => fleet.FleetId == fleetId,
            CrewListScope.ForPrincipals(var boundary) =>
                (boundary.FleetId is null || boundary.FleetId == fleetId) &&
                target.EffectivePrincipalId is int id && boundary.PrincipalIds.Contains(id),
            _ => false
        };
    }

    public static bool CanOpenInactiveProfile(bool isAdmin)
    {
        return isAdmin;
    }
}
