namespace AviorCrewMgt.Application.Authorization;

public sealed class CrewScopeResolver(
    ISuperAdminAccessReader superAdmins,
    IOperationsFleetReader operationsFleets,
    ICrewAccessReader directory)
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
        restriction ??= await directory.InheritedPrincipalSelectionAsync(userId, cancellationToken);
        return DirectoryCrewPolicy.Resolve(assignment, names, restriction);
    }
}
