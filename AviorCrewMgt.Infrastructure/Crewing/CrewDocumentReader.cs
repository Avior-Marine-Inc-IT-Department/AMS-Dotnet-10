using System.Data;
using AviorCrewMgt.Application.Authorization;
using AviorCrewMgt.Application.Crewing;
using Microsoft.Data.SqlClient;

namespace AviorCrewMgt.Infrastructure.Crewing;

internal sealed class CrewDocumentReader(IConfiguration configuration) : ICrewDocumentReader
{
    private readonly string connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("The DefaultConnection connection string is missing.");

    private const string FileFields = """
        f.DocuFileId, f.FileName, f.ContentType, DATALENGTH(f.Content) AS FileLength
        """;

    public async Task<ScopedCrewResult<CrewDocuments>?> ReadAsync(
        int crewId, CrewListScope scope, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        // Start with the catalog so an authorized crew member with no documents still has all tabs.
        command.CommandText = $"""
            SELECT {TargetFields(scope)}, c.DocCategoryID, c.DocCategoryName,
                d.CrewDocID, d.CrewID, d.DocTypeID, t.DocTypeName, d.DocNumber,
                d.IssueDate, d.Expiration, d.DocStatus, d.DaysBeforeExpired, d.AlertCount,
                {FileFields}
            FROM dbo.People p
            CROSS JOIN dbo.DocCategories c
            LEFT JOIN dbo.CrewDocs d ON d.CrewID = p.ID AND d.DocCategoryID = c.DocCategoryID
            LEFT JOIN dbo.DocTypes t ON t.DocTypeID = d.DocTypeID
            LEFT JOIN dbo.DocuFiles f ON f.CrewDocID = d.CrewDocID AND DATALENGTH(f.Content) > 0
            {Filter(command, crewId, scope)}
            ORDER BY c.DocCategoryID, d.CrewDocID DESC, f.DocuFileId
            """;

        await connection.OpenAsync(ct);
        await using var row = await command.ExecuteReaderAsync(ct);
        if (!await row.ReadAsync(ct)) return null;
        var target = Target(row);
        var categories = new Dictionary<int, CrewDocumentCategory>();
        var documents = new List<CrewDocument>();
        var files = new List<CrewDocumentFile>();
        do
        {
            var categoryId = (int)row["DocCategoryID"];
            categories.TryAdd(categoryId, new(categoryId, row["DocCategoryName"] as string));
            if (row["CrewDocID"] is not int id) continue;

            // Only collapse repeated file rows. Legacy duplicates have distinct document IDs.
            if (documents.Count == 0 || documents[^1].Id != id)
            {
                files = [];
                documents.Add(new(id, (int)row["CrewID"], categoryId, row["DocTypeID"] as int?,
                    row["DocTypeName"] as string, row["DocNumber"] as string,
                    Date(row["IssueDate"]), Date(row["Expiration"]), row["DocStatus"] as string,
                    (int)row["DaysBeforeExpired"], (int)row["AlertCount"], files));
            }
            if (row["DocuFileId"] is int) files.Add(FileMetadata(row));
        } while (await row.ReadAsync(ct));

        var ordered = CrewDocumentService.CategoryIds.Where(categories.ContainsKey).Select(id => categories[id]);
        return new(target, new(ordered.ToArray(), documents));
    }

    public async Task<IReadOnlyList<ScopedCrewResult<CrewDocumentAudit>>> ReadAuditsAsync(
        int crewId, CrewListScope scope, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        // Legacy raw URLs can contain a virtual directory. Match the entire route suffix, never an ID prefix.
        // Keep this scan separate from metadata and never select the serialized request.
        command.CommandText = $"""
            WITH scoped AS (
                SELECT {TargetFields(scope)}, d.CrewID, d.CrewDocID, c.DocCategoryID
                FROM dbo.People p
                JOIN dbo.CrewDocs d ON d.CrewID = p.ID
                JOIN dbo.DocCategories c ON c.DocCategoryID = d.DocCategoryID
                {Filter(command, crewId, scope)}
            ), events AS (
                SELECT s.*, a.UserName, a.TimeAccessed,
                    ROW_NUMBER() OVER (PARTITION BY s.DocCategoryID ORDER BY a.TimeAccessed DESC, a.AuditID DESC) AS rn
                FROM scoped s
                INNER HASH JOIN dbo.Audits a ON s.CrewDocID = TRY_CONVERT(int,
                    RIGHT(a.URLAccessed, CHARINDEX('/', REVERSE(a.URLAccessed) + '/') - 1))
                WHERE a.UserName IS NOT NULL AND a.TimeAccessed IS NOT NULL
                    AND (a.URLAccessed LIKE N'%/CrewDoc/EditDocument/' + CONVERT(nvarchar(11), s.CrewDocID)
                      OR a.URLAccessed LIKE N'%/Query/EditDocument/' + CONVERT(nvarchar(11), s.CrewDocID)
                      OR a.URLAccessed LIKE N'%/Documents/EditDocument/' + CONVERT(nvarchar(11), s.CrewDocID)
                      OR a.URLAccessed LIKE N'%/CrewDoc/MoveDocument/' + CONVERT(nvarchar(11), s.CrewDocID))
            )
            SELECT ID, EmploymentStatus, FleetID, EffectivePrincipalID, CrewID, DocCategoryID, UserName, TimeAccessed
            FROM events WHERE rn = 1
            """;
        await connection.OpenAsync(ct);
        await using var row = await command.ExecuteReaderAsync(ct);
        var records = new List<ScopedCrewResult<CrewDocumentAudit>>();
        while (await row.ReadAsync(ct))
        {
            records.Add(new(Target(row), new((int)row["CrewID"], (int)row["DocCategoryID"],
                (string)row["UserName"], (DateTime)row["TimeAccessed"])));
        }
        return records;
    }

    public async Task<bool> ReadFileAsync(int crewId, int documentId, int fileId, CrewListScope scope,
        Func<ScopedCrewResult<CrewDocumentAttachment>, Stream, CancellationToken, Task<bool>> consume,
        CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT {TargetFields(scope)}, d.CrewID, d.CrewDocID, c.DocCategoryID, {FileFields}, f.Content
            FROM dbo.People p
            JOIN dbo.CrewDocs d ON d.CrewID = p.ID
            JOIN dbo.DocCategories c ON c.DocCategoryID = d.DocCategoryID
            JOIN dbo.DocuFiles f ON f.CrewDocID = d.CrewDocID
            {Filter(command, crewId, scope)}
                AND d.CrewDocID = @documentId AND f.DocuFileId = @fileId AND DATALENGTH(f.Content) > 0
            """;
        command.Parameters.Add("@documentId", SqlDbType.Int).Value = documentId;
        command.Parameters.Add("@fileId", SqlDbType.Int).Value = fileId;
        await connection.OpenAsync(ct);
        await using var row = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess | CommandBehavior.SingleRow, ct);
        if (!await row.ReadAsync(ct)) return false;

        var target = Target(row);
        var attachment = new CrewDocumentAttachment((int)row["CrewID"], (int)row["CrewDocID"],
            (int)row["DocCategoryID"], FileMetadata(row));
        await using var stream = row.GetStream(row.GetOrdinal("Content"));
        return await consume(new(target, attachment), stream, ct);
    }

    private static string Filter(SqlCommand command, int crewId, CrewListScope scope)
    {
        command.Parameters.Add("@crewId", SqlDbType.Int).Value = crewId;
        var categories = string.Join(",", CrewDocumentService.CategoryIds);
        return $"{CrewScopeSql.Filter(command, scope)} AND p.ID = @crewId AND c.DocCategoryID IN ({categories})";
    }

    private static string TargetFields(CrewListScope scope)
    {
        var principal = scope is CrewListScope.ForPrincipals ? "accessScope.EffectivePrincipalID" : "NULL";
        return $"p.ID, p.EmploymentStatus, p.FleetID, {principal} AS EffectivePrincipalID";
    }

    private static CrewProfileTarget Target(SqlDataReader row) =>
        new((int)row["ID"], row["EmploymentStatus"] as string, row["FleetID"] as int?,
            row["EffectivePrincipalID"] as int?);

    private static CrewDocumentFile FileMetadata(SqlDataReader row) =>
        new((int)row["DocuFileId"], row["FileName"] as string, row["ContentType"] as string, (long)row["FileLength"]);

    private static DateOnly? Date(object value) => value is DateTime date ? DateOnly.FromDateTime(date) : null;
}
