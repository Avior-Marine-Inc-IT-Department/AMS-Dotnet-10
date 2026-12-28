using AviorCrewMgt.Application.Authorization;

namespace AviorCrewMgt.Application.Crewing;

public sealed record CrewProfileTarget(int Id, string? EmploymentStatus, int? FleetId, int? EffectivePrincipalId);

public sealed record ScopedCrewResult<T>(CrewProfileTarget Target, T Value);

public interface ICrewProfileReader
{
    Task<ScopedCrewResult<CrewProfile>?> ReadAsync(int id, CrewListScope scope, CancellationToken ct);
    Task<ScopedCrewResult<CrewPhoto>?> ReadPhotoAsync(int id, CrewListScope scope, CancellationToken ct);
}

public sealed class CrewProfileService(CrewScopeResolver resolver, ICrewProfileReader reader)
{
    public async Task<CrewProfile?> GetForUserAsync(string userId, int id, CancellationToken ct)
    {
        var scope = await ResolveAsync(userId, id, ct);
        if (scope is null) return null;

        var row = await reader.ReadAsync(id, scope, ct);
        if (row is null || row.Value.Id != id || row.Target.Id != id ||
            !CrewProfileAccess.CanRead(scope, row.Target)) return null;

        return CrewProfileAccess.CanReadGovernmentNumbers(scope)
            ? row.Value : row.Value with { GovernmentNumbers = null };
    }

    public async Task<CrewPhoto?> GetPhotoForUserAsync(string userId, int id, CancellationToken ct)
    {
        var scope = await ResolveAsync(userId, id, ct);
        if (scope is null) return null;

        var row = await reader.ReadPhotoAsync(id, scope, ct);
        return row?.Target.Id == id && CrewProfileAccess.CanRead(scope, row.Target) ? row.Value : null;
    }

    private Task<CrewListScope?> ResolveAsync(string userId, int id, CancellationToken ct) =>
        id <= 0 || string.IsNullOrWhiteSpace(userId)
            ? Task.FromResult<CrewListScope?>(null)
            : resolver.ResolveAsync(userId, ct);
}
