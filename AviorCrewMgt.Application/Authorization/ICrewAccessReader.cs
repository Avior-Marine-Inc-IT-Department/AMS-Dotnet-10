namespace AviorCrewMgt.Application.Authorization;

public interface ICrewAccessReader
{
    Task<List<string>> GetAccessNamesAsync(string userId, CancellationToken ct);
    Task<int[]?> PrincipalSelectionAsync(string id,CancellationToken ct);
    Task<int[]?> InheritedPrincipalSelectionAsync(string userId, CancellationToken ct);
}
