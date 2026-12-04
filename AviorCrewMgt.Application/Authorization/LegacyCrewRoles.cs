namespace AviorCrewMgt.Application.Authorization;

internal static class LegacyCrewRoles
{
    private static readonly Dictionary<string,int[]> External = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Noatun"] = [1031,1039], ["Hydra"] = [1022], ["Boomsma"] = [1042,1037], ["Yokohama"] = [1043]
    };

    private static readonly HashSet<string> Readers = new(StringComparer.OrdinalIgnoreCase)
    {
        "Query","Training","Recruitment","Accounting","Processing","ProcessingManager","QAM","pni","RecruitmentTraining"
    };

    internal static int[]? PrincipalIds(IReadOnlyList<string> names)
    {
        var matched = names.Where(External.ContainsKey).ToArray();
        return matched.Length == 0 ? null : matched.SelectMany(name => External[name]).Distinct().ToArray();
    }

    internal static bool CanQuery(IReadOnlyList<string> names) => names.Any(Readers.Contains);
}
