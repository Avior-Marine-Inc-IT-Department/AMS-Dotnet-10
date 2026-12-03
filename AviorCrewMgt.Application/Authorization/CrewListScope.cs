namespace AviorCrewMgt.Application.Authorization;

public abstract record CrewListScope
{
    private CrewListScope() { }

    public sealed record AllCrew : CrewListScope;
    public sealed record ActiveCrewInFleet(int FleetId) : CrewListScope;
    public sealed record ActiveCrewAcrossFleets : CrewListScope;

    public sealed record ForPrincipals(PrincipalCrewScope Selection) : CrewListScope;

    public static CrewListScope? FromSuperAdminOrOperations(
        bool isSuperAdmin,
        int? operationsFleetId)
    {
        if (isSuperAdmin)
        {
            return new AllCrew();
        }

        if (operationsFleetId is int fleetId)
        {
            return new ActiveCrewInFleet(fleetId);
        }

        return null;
    }
}