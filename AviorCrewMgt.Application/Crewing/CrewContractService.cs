using AviorCrewMgt.Application.Authorization;

namespace AviorCrewMgt.Application.Crewing;

public sealed record ContractPlacement(int? FleetId, string? Fleet, int? PrincipalId, string? Principal,
    int? VesselId, string? Vessel, int? RankId, string? Rank);

public sealed record CrewAssignment(int Id, int CrewId, ContractPlacement Placement, string? Status,
    DateOnly? Departure, DateOnly? SignOn, bool DepartureConfirmed, DateOnly? SignOff, DateOnly? Arrival,
    bool ArrivalConfirmed, int DepartureTravelDays, int SeaDays, int ArrivalTravelDays, bool WithContract);

public sealed record CrewContract(int Id, int CrewId, int? AssignmentId, ContractPlacement Placement,
    int Number, string? Status, string? Remarks, DateOnly? Signed, DateOnly? Start, DateOnly? End,
    int DurationMonths, IReadOnlyList<CrewDocumentFile> Files)
{
    public bool IsPlaceholder => string.Equals(Status?.Trim(), "NO CONTRACT", StringComparison.OrdinalIgnoreCase);
}

public sealed record CrewContractRecords(IReadOnlyList<CrewAssignment> Assignments, IReadOnlyList<CrewContract> Contracts)
{
    public CrewContractSection Section(bool history)
    {
        // Projected sign-off dates are already populated while on board.
        var current = Assignments.Where(a => a.Status?.Trim().ToUpperInvariant() is "ASSIGNED" or "ON-BOARD")
            .MaxBy(a => a.Id);
        var contract = current is null ? null : Contracts
            .Where(c => c.AssignmentId == current.Id && c.CrewId == current.CrewId &&
                !string.Equals(c.Status?.Trim(), "FINISHED CONTRACT", StringComparison.OrdinalIgnoreCase))
            .OrderBy(c => c.IsPlaceholder).ThenByDescending(c => c.Id).FirstOrDefault();

        return history
            ? new(true, Assignments.Where(a => a.Id != current?.Id).ToArray(),
                Contracts.Where(c => c.Id != contract?.Id).ToArray())
            : new(false, current is null ? [] : [current], contract is null ? [] : [contract]);
    }
}

public sealed record CrewContractSection(bool IsHistory, IReadOnlyList<CrewAssignment> Assignments,
    IReadOnlyList<CrewContract> Contracts);

public sealed record ContractAttachment(CrewContract Contract, CrewAssignment Assignment, CrewDocumentFile File);

public interface ICrewContractReader
{
    Task<ScopedCrewResult<CrewContractRecords>?> ReadAsync(int crewId, CrewListScope scope, CancellationToken ct);

    Task<bool> ReadFileAsync(int crewId, int contractId, int fileId, CrewListScope scope,
        Func<ScopedCrewResult<ContractAttachment>, Stream, CancellationToken, Task<bool>> consume,
        CancellationToken ct);
}

public sealed class CrewContractService(CrewScopeResolver resolver, ICrewContractReader reader)
{
    public async Task<CrewContractRecords?> GetForUserAsync(string userId, int crewId, CancellationToken ct)
    {
        var scope = await ResolveAsync(userId, crewId, ct);
        if (scope is null) return null;
        var result = await reader.ReadAsync(crewId, scope, ct);
        if (result is null || result.Target.Id != crewId || !CrewProfileAccess.CanRead(scope, result.Target))
            return null;

        var data = result.Value;
        if (data.Assignments.Any(a => a.CrewId != crewId) || data.Contracts.Any(c => c.CrewId != crewId))
            return null;

        var assignments = data.Assignments.ToDictionary(a => a.Id);
        var contracts = data.Contracts.Select(c =>
            c.AssignmentId is int id && assignments.TryGetValue(id, out var a) && CanReadFile(result.Target, c, a)
                ? c : c with { Files = [] }).ToArray();
        return new(data.Assignments, contracts);
    }

    public async Task<bool> ReadFileForUserAsync(string userId, int crewId, int contractId, int fileId,
        Func<CrewDocumentFile, Stream, CancellationToken, Task> consume, CancellationToken ct)
    {
        if (contractId <= 0 || fileId <= 0) return false;
        var scope = await ResolveAsync(userId, crewId, ct);
        if (scope is null) return false;

        return await reader.ReadFileAsync(crewId, contractId, fileId, scope, async (result, stream, token) =>
        {
            var (contract, assignment, file) = result.Value;
            if (result.Target.Id != crewId || !CrewProfileAccess.CanRead(scope, result.Target) ||
                contract.Id != contractId || file.Id != fileId || file.Length <= 0 ||
                !CanReadFile(result.Target, contract, assignment)) return false;

            await consume(file, stream, token);
            return true;
        }, ct);
    }

    private static bool CanReadFile(CrewProfileTarget target, CrewContract contract, CrewAssignment assignment) =>
        contract.CrewId == target.Id && assignment.CrewId == target.Id && contract.AssignmentId == assignment.Id &&
        !contract.IsPlaceholder && target.FleetId is > 0 && target.EffectivePrincipalId is > 0 &&
        contract.Placement.FleetId == target.FleetId && assignment.Placement.FleetId == target.FleetId &&
        contract.Placement.PrincipalId == target.EffectivePrincipalId &&
        assignment.Placement.PrincipalId == target.EffectivePrincipalId;

    private Task<CrewListScope?> ResolveAsync(string userId, int crewId, CancellationToken ct) =>
        crewId <= 0 || string.IsNullOrWhiteSpace(userId)
            ? Task.FromResult<CrewListScope?>(null)
            : resolver.ResolveAsync(userId, ct);
}
