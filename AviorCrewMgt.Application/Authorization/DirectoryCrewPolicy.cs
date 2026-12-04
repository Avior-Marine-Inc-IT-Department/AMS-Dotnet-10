namespace AviorCrewMgt.Application.Authorization;

public sealed record PrincipalCrewScope(int[] PrincipalIds, int? FleetId);

public static class DirectoryCrewPolicy
{
    public static CrewListScope? Resolve(OperationsFleetAssignment operations, IReadOnlyList<string> names,
        int[]? individualPrincipalIds)
    {
        if (operations is OperationsFleetAssignment.Invalid) return null;
        int? fleet = (operations as OperationsFleetAssignment.Assigned)?.FleetId;
        var ids = individualPrincipalIds ?? LegacyCrewRoles.PrincipalIds(names);
        if (ids is not null)
        {
            return ids.Length == 0 ? null : new CrewListScope.ForPrincipals(new(ids, fleet));
        }
        if (fleet.HasValue) return new CrewListScope.ActiveCrewInFleet(fleet.Value);
        return LegacyCrewRoles.CanQuery(names) ? new CrewListScope.ActiveCrewAcrossFleets() : null;
    }
}
