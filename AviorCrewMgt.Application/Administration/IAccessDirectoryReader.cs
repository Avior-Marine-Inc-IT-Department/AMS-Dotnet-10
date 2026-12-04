namespace AviorCrewMgt.Application.Administration;

public interface IAccessDirectoryReader
{
    Task<AccessDirectory> ReadAsync(string section, string? selected, CancellationToken ct);
    Task<List<DirectoryEntry>> PrincipalsAsync(CancellationToken ct);
    Task<int[]?> PrincipalSelectionAsync(string id,CancellationToken ct);
    Task<bool> GroupScopesAvailableAsync(CancellationToken ct);
    Task<int[]?> GroupPrincipalSelectionAsync(int? groupId, string? userId, CancellationToken ct);
}
