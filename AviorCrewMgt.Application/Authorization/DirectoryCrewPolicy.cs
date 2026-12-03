namespace AviorCrewMgt.Application.Authorization;

public sealed record PrincipalCrewScope(int[] PrincipalIds, int? FleetId);

public static class DirectoryCrewPolicy
{
    private static readonly Dictionary<string,int[]> External = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Noatun"] = [1031,1039], ["Hydra"] = [1022], ["Boomsma"] = [1042,1037], ["Yokohama"] = [1043]
    };

    private static readonly HashSet<string> Readers = new(StringComparer.OrdinalIgnoreCase)
    {
        "Query","Training","Recruitment","Accounting","Processing","ProcessingManager","QAM","pni","RecruitmentTraining"
    };

    public static CrewListScope? Resolve(OperationsFleetAssignment operations, IReadOnlyList<string> names,
        int[]? individualPrincipalIds)
    {
        if (operations is OperationsFleetAssignment.Invalid) return null;
        int? fleet = (operations as OperationsFleetAssignment.Assigned)?.FleetId;
        var external = names.Where(External.ContainsKey).ToArray();
        if (individualPrincipalIds != null || external.Length > 0)
        {
            var ids = individualPrincipalIds ?? external.SelectMany(n => External[n]).Distinct().ToArray();
            return ids.Length == 0 ? null : new CrewListScope.ForPrincipals(new(ids,fleet));
        }
        if (fleet.HasValue) return new CrewListScope.ActiveCrewInFleet(fleet.Value);
        return names.Any(Readers.Contains) ? new CrewListScope.ActiveCrewAcrossFleets() : null;
    }
}
