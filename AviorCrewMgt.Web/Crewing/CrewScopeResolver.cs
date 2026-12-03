using AviorCrewMgt.Infrastructure.Administration;
using AviorCrewMgt.Application.Authorization;
using AviorCrewMgt.Infrastructure.Identity;

namespace AviorCrewMgt.Web.Crewing;

internal sealed class CrewScopeResolver(
    SuperAdminAccessReader superAdmins,
    OperationsFleetReader operationsFleets,
    AccessDirectoryStore directory)
{
    public async Task<CrewListScope?> ResolveAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        if (await superAdmins.IsSuperAdminAsync(userId, cancellationToken))
        {
            return new CrewListScope.AllCrew();
        }

        var assignment = await operationsFleets.FindAssignmentAsync(
            userId, cancellationToken);

        var names = await directory.GetAccessNamesAsync(userId, cancellationToken);
        var restriction = await directory.PrincipalSelectionAsync(userId, cancellationToken);
        restriction ??= await directory.GroupPrincipalSelectionAsync(null, userId, cancellationToken);
        return DirectoryCrewPolicy.Resolve(assignment, names, restriction);
    }
}