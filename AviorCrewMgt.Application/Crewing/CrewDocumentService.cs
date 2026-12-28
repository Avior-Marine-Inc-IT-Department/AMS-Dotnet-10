using AviorCrewMgt.Application.Authorization;

namespace AviorCrewMgt.Application.Crewing;

public sealed record CrewDocumentCategory(int Id, string? Name);

public sealed record CrewDocumentAudit(int CrewId, int CategoryId, string Actor, DateTime Accessed);

public sealed record CrewDocumentFile(int Id, string? Name, string? ContentType, long Length);

public sealed record CrewDocument(
    int Id, int CrewId, int CategoryId, int? TypeId, string? TypeName, string? Number,
    DateOnly? IssueDate, DateOnly? Expiration, string? Status, int DaysBeforeExpired, int AlertCount,
    IReadOnlyList<CrewDocumentFile> Files);

public sealed record CrewDocuments(
    IReadOnlyList<CrewDocumentCategory> Categories, IReadOnlyList<CrewDocument> Documents);

public sealed record CrewDocumentAttachment(int CrewId, int DocumentId, int CategoryId, CrewDocumentFile File);

public interface ICrewDocumentReader
{
    Task<ScopedCrewResult<CrewDocuments>?> ReadAsync(int crewId, CrewListScope scope, CancellationToken ct);

    Task<IReadOnlyList<ScopedCrewResult<CrewDocumentAudit>>> ReadAuditsAsync(
        int crewId, CrewListScope scope, CancellationToken ct);

    Task<bool> ReadFileAsync(int crewId, int documentId, int fileId, CrewListScope scope,
        Func<ScopedCrewResult<CrewDocumentAttachment>, Stream, CancellationToken, Task<bool>> consume,
        CancellationToken ct);
}

public sealed class CrewDocumentService(CrewScopeResolver resolver, ICrewDocumentReader reader)
{
    public static IReadOnlyList<int> CategoryIds { get; } =
        Array.AsReadOnly<int>([1, 2, 3, 4, 7, 5, 6, 10, 11, 9, 8, 12, 15]);

    public async Task<CrewDocuments?> GetForUserAsync(string userId, int crewId, CancellationToken ct)
    {
        var scope = await ResolveAsync(userId, crewId, ct);
        if (scope is null) return null;

        var result = await reader.ReadAsync(crewId, scope, ct);
        if (result is null || result.Target.Id != crewId || !CrewProfileAccess.CanRead(scope, result.Target))
            return null;

        var data = result.Value;
        if (data.Categories.Any(c => !CategoryIds.Contains(c.Id)) ||
            data.Documents.Any(d => d.CrewId != crewId || !CategoryIds.Contains(d.CategoryId)))
            return null;

        return data;
    }

    public async Task<IReadOnlyList<CrewDocumentAudit>?> GetAuditsForUserAsync(
        string userId, int crewId, CancellationToken ct)
    {
        var scope = await ResolveAsync(userId, crewId, ct);
        if (scope is null) return null;
        var rows = await reader.ReadAuditsAsync(crewId, scope, ct);
        if (rows.Any(row => row.Target.Id != crewId || row.Value.CrewId != crewId ||
            !CrewProfileAccess.CanRead(scope, row.Target) || !CategoryIds.Contains(row.Value.CategoryId)))
            return null;

        return rows.Select(row => row.Value).ToArray();
    }

    // Preview and download share the same permission. Consume the stream before the callback returns.
    public async Task<bool> ReadFileForUserAsync(string userId, int crewId, int documentId, int fileId,
        Func<CrewDocumentFile, Stream, CancellationToken, Task> consume, CancellationToken ct)
    {
        if (documentId <= 0 || fileId <= 0) return false;
        var scope = await ResolveAsync(userId, crewId, ct);
        if (scope is null) return false;

        return await reader.ReadFileAsync(crewId, documentId, fileId, scope, async (result, stream, token) =>
        {
            var attachment = result.Value;
            if (result.Target.Id != crewId || !CrewProfileAccess.CanRead(scope, result.Target) ||
                attachment.CrewId != crewId || attachment.DocumentId != documentId ||
                !CategoryIds.Contains(attachment.CategoryId) || attachment.File.Id != fileId ||
                attachment.File.Length <= 0)
                return false;

            await consume(attachment.File, stream, token);
            return true;
        }, ct);
    }

    private Task<CrewListScope?> ResolveAsync(string userId, int crewId, CancellationToken ct) =>
        crewId <= 0 || string.IsNullOrWhiteSpace(userId)
            ? Task.FromResult<CrewListScope?>(null)
            : resolver.ResolveAsync(userId, ct);
}
