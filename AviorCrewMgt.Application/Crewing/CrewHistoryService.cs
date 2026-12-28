using AviorCrewMgt.Application.Authorization;

namespace AviorCrewMgt.Application.Crewing;

public sealed record VesselHistory(int CrewId, int LegacyKey, string? Vessel, string? Type, int? Grt,
    string? Principal, string? Rank, string? Fleet, DateOnly? Start, DateOnly? End, int? Months,
    string? Status, string? Remarks);

public sealed record JobHistory(int CrewId, string? Vessel, string? Type, int? Grt, string? Rank,
    DateOnly? SignOn, DateOnly? SignOff, int? Months, string? Agency, string? Principal, string? Reason,
    string? Flag, string? Engine, string? Power, string? Route);

public sealed record HistoryDocument(int CrewId, int Id, bool Performance, string? Type, string? Number,
    DateOnly? Issued, DateOnly? Expires, string? Remarks, IReadOnlyList<CrewDocumentFile> Files);

public sealed record CrewHistory(IReadOnlyList<VesselHistory> Vessels, IReadOnlyList<JobHistory> Jobs,
    IReadOnlyList<HistoryDocument> Documents);

public sealed record ServicePeriod(CrewAssignment? Assignment, CrewContract? Contract, VesselHistory? Archive)
{
    public DateOnly? Start => Contract?.Start ?? Assignment?.SignOn ?? Archive?.Start;
    public DateOnly? End => Contract?.End ?? Assignment?.SignOff ?? Archive?.End;

    private bool Matches(VesselHistory row) =>
        row.LegacyKey > 0 && (row.LegacyKey == Contract?.Id || row.LegacyKey == Assignment?.Id) &&
        row.CrewId == (Contract?.CrewId ?? Assignment?.CrewId) &&
        row.Start.HasValue && row.Start == Start && row.End == End &&
        !string.IsNullOrWhiteSpace(row.Vessel) && string.Equals(row.Vessel.Trim(),
            (Contract?.Placement.Vessel ?? Assignment?.Placement.Vessel)?.Trim(), StringComparison.OrdinalIgnoreCase);

    private static IEnumerable<ServicePeriod> Group(CrewContractSection section)
    {
        var assignments = section.Assignments.ToDictionary(a => a.Id);
        var linked = new HashSet<int>();
        foreach (var c in section.Contracts)
        {
            var a = c.AssignmentId is int id ? assignments.GetValueOrDefault(id) : null;
            if (a != null) linked.Add(a.Id);
            yield return new(a, c, null);
        }
        foreach (var a in section.Assignments.Where(a => !linked.Contains(a.Id)))
            yield return new(a, null, null);
    }

    public static IReadOnlyList<ServicePeriod> Combine(CrewContractRecords records, IEnumerable<VesselHistory> archive)
    {
        var current = Group(records.Section(false)).SingleOrDefault();
        var periods = Group(records.Section(true)).ToList();
        foreach (var row in archive)
        {
            if (current?.Matches(row) == true) continue;
            var matches = periods.Where(p => p.Matches(row)).Take(2).ToArray();
            if (matches.Length == 1 && matches[0].Archive == null)
                periods[periods.IndexOf(matches[0])] = matches[0] with { Archive = row };
            else
                periods.Add(new(null, null, row));
        }
        return periods.OrderByDescending(p => p.End ?? p.Start).ThenByDescending(p => p.Start).ToArray();
    }
}

public interface ICrewHistoryReader
{
    Task<ScopedCrewResult<CrewHistory>?> ReadAsync(int crewId, CrewListScope scope, CancellationToken ct);
    Task<bool> ReadFileAsync(int crewId, bool performance, int recordId, int fileId, CrewListScope scope,
        Func<CrewDocumentFile, Stream, CancellationToken, Task> consume, CancellationToken ct);
}

public sealed class CrewHistoryService(CrewScopeResolver resolver, ICrewHistoryReader reader)
{
    public async Task<CrewHistory?> GetForUserAsync(string userId, int crewId, CancellationToken ct)
    {
        if (crewId <= 0 || string.IsNullOrWhiteSpace(userId)) return null;
        var scope = await resolver.ResolveAsync(userId, ct);
        if (scope == null) return null;
        var result = await reader.ReadAsync(crewId, scope, ct);
        if (result == null || result.Target.Id != crewId || !CrewProfileAccess.CanRead(scope, result.Target))
            return null;
        var data = result.Value;
        return data.Vessels.Any(v => v.CrewId != crewId) || data.Jobs.Any(j => j.CrewId != crewId) ||
            data.Documents.Any(d => d.CrewId != crewId) ? null : data;
    }

    public async Task<bool> ReadFileForUserAsync(string userId, int crewId, bool performance, int recordId, int fileId,
        Func<CrewDocumentFile, Stream, CancellationToken, Task> consume, CancellationToken ct)
    {
        if (crewId <= 0 || recordId <= 0 || fileId <= 0 || string.IsNullOrWhiteSpace(userId)) return false;
        var scope = await resolver.ResolveAsync(userId, ct);
        return scope != null && await reader.ReadFileAsync(crewId, performance, recordId, fileId, scope, consume, ct);
    }
}
