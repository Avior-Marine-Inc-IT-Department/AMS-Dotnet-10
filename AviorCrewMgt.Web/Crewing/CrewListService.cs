using AviorCrewMgt.Application.Authorization;
using AviorCrewMgt.Application.Crewing;
using AviorCrewMgt.Infrastructure.Crewing;

namespace AviorCrewMgt.Web.Crewing;

public sealed class CrewListService
{
    private readonly CrewScopeResolver _scopeResolver;
    private readonly CrewListReader _crewList;

    internal CrewListService(CrewScopeResolver scopeResolver, CrewListReader crewList)
    {
        _scopeResolver = scopeResolver;
        _crewList = crewList;
    }

    public async Task<CrewListPage?> GetForUserAsync(string userId, CrewListQuery query, CancellationToken ct)
    {
        var scope = await _scopeResolver.ResolveAsync(userId, ct);
        if (scope is null) return null;
        return await _crewList.ReadAsync(scope, query.Normalize(), ct);
    }
}
