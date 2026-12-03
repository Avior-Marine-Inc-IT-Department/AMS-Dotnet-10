using AviorCrewMgt.Application.Authorization;
using AviorCrewMgt.Infrastructure.Crewing;
using AviorCrewMgt.Infrastructure.Identity;
using AviorCrewMgt.Web.ViewModels;

namespace AviorCrewMgt.Web.Crewing;

public sealed class CrewListService
{
    private readonly CrewScopeResolver _scopeResolver;
    private readonly CrewListReader _crewList;

    internal CrewListService(
        CrewScopeResolver scopeResolver,
        CrewListReader crewList)
    {
        _scopeResolver = scopeResolver;
        _crewList = crewList;
    }

    public async Task<IReadOnlyList<CrewListItemViewModel>?> GetForUserAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var scope = await _scopeResolver.ResolveAsync(userId, cancellationToken);

        if (scope is null)
        {
            return null;
        }

        var rows = await _crewList.ReadAsync(scope, cancellationToken);

        return rows.Select(row => new CrewListItemViewModel(
            row.LastName,
            row.FirstName,
            row.MiddleName,
            row.FleetId,
            row.EmploymentStatus)).ToList();
    }
}