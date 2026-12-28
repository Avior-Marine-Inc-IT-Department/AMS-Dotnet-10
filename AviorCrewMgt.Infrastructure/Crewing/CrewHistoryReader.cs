using System.Data;
using AviorCrewMgt.Application.Authorization;
using AviorCrewMgt.Application.Crewing;
using Microsoft.Data.SqlClient;

namespace AviorCrewMgt.Infrastructure.Crewing;

internal sealed class CrewHistoryReader(IConfiguration configuration) : ICrewHistoryReader
{
    private readonly string connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Missing DefaultConnection.");

    private static string Person(SqlCommand command, int crewId, CrewListScope scope)
    {
        command.Parameters.Add("@crewId", SqlDbType.Int).Value = crewId;
        var principal = scope is CrewListScope.ForPrincipals ? "" : CrewScopeSql.EffectivePrincipal;
        return $"""
            SELECT p.ID, p.EmploymentStatus, p.FleetID, accessScope.EffectivePrincipalID
            FROM dbo.People p {principal}
            {CrewScopeSql.Filter(command, scope)} AND p.ID=@crewId
            """;
    }

    private static string Documents(string kind) => $"""
        SELECT h.CrewID, h.Crew{kind}HistID, h.{kind}Type, h.DocNumber, h.IssueDate, h.Expiration, h.Remarks,
            f.{kind}DocFileId, f.FileName, f.ContentType, DATALENGTH(f.Content)
        FROM dbo.Crew{kind}Hists h
        LEFT JOIN dbo.{kind}DocFiles f ON f.Crew{kind}HistID=h.Crew{kind}HistID AND DATALENGTH(f.Content)>0
        WHERE h.CrewID=@crewId ORDER BY h.IssueDate DESC, h.Crew{kind}HistID DESC, f.{kind}DocFileId;
        """;

    public async Task<ScopedCrewResult<CrewHistory>?> ReadAsync(int crewId, CrewListScope scope, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            {Person(command, crewId, scope)};
            IF @@ROWCOUNT = 0 RETURN;
            SELECT CrewID,CrewAssignmentID,VesselName,VesselType,GRT,PrincipalName,RankName,FleetName,
                StartofContract,EndofContract,ContractDuration,Status,Remarks
            FROM dbo.AviorHists WHERE CrewID=@crewId ORDER BY EndofContract DESC, AviorHistID DESC;
            SELECT CrewID,VesselName,VesselType,GRT,[Rank],SignOn,Signoff,MonthsOnboard,ManningAgency,Principal,Reason,
                VesselFlag,EngineType,Power,TradingRoute
            FROM dbo.CrewEmployHists WHERE CrewID=@crewId ORDER BY Signoff DESC, CrewHistID DESC;
            {Documents("Med")}
            {Documents("Perf")}
            """;
        await connection.OpenAsync(ct);
        await using var r = await command.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) return null;
        string? Text(int i) => r[i] as string;
        DateOnly? Date(int i) => r[i] is DateTime d ? DateOnly.FromDateTime(d) : null;
        var target = new CrewProfileTarget(r.GetInt32(0), Text(1), r[2] as int?, r[3] as int?);
        var vessels = new List<VesselHistory>();
        var jobs = new List<JobHistory>();
        var documents = new List<HistoryDocument>();
        await r.NextResultAsync(ct);
        while (await r.ReadAsync(ct))
            vessels.Add(new(r.GetInt32(0), r.GetInt32(1), Text(2), Text(3), r[4] as int?, Text(5), Text(6),
                Text(7), Date(8), Date(9), r[10] as int?, Text(11), Text(12)));
        await r.NextResultAsync(ct);
        while (await r.ReadAsync(ct))
            jobs.Add(new(r.GetInt32(0), Text(1), Text(2), r[3] as int?, Text(4), Date(5), Date(6),
                r[7] as int?, Text(8), Text(9), Text(10), Text(11), Text(12), Text(13), Text(14)));
        foreach (var performance in new[] { false, true })
        {
            await r.NextResultAsync(ct);
            var files = new Dictionary<int, List<CrewDocumentFile>>();
            while (await r.ReadAsync(ct))
            {
                int id = r.GetInt32(1);
                if (!files.TryGetValue(id, out var list))
                {
                    files[id] = list = [];
                    documents.Add(new(r.GetInt32(0), id, performance, Text(2), Text(3), Date(4), Date(5), Text(6), list));
                }
                if (r[7] is int fileId) list.Add(new(fileId, Text(8), Text(9), Convert.ToInt64(r[10])));
            }
        }
        return new(target, new(vessels, jobs, documents));
    }

    public async Task<bool> ReadFileAsync(int crewId, bool performance, int recordId, int fileId, CrewListScope scope,
        Func<CrewDocumentFile, Stream, CancellationToken, Task> consume, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        var kind = performance ? "Perf" : "Med";
        command.Parameters.Add("@recordId", SqlDbType.Int).Value = recordId;
        command.Parameters.Add("@fileId", SqlDbType.Int).Value = fileId;
        command.CommandText = $"""
            WITH person AS ({Person(command, crewId, scope)})
            SELECT f.FileName, f.ContentType, DATALENGTH(f.Content), f.Content
            FROM person p JOIN dbo.Crew{kind}Hists h ON h.CrewID=p.ID
            JOIN dbo.{kind}DocFiles f ON f.Crew{kind}HistID=h.Crew{kind}HistID
            WHERE h.Crew{kind}HistID=@recordId AND f.{kind}DocFileId=@fileId AND DATALENGTH(f.Content)>0
            """;
        await connection.OpenAsync(ct);
        await using var r = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess, ct);
        if (!await r.ReadAsync(ct)) return false;
        var file = new CrewDocumentFile(fileId, r[0] as string, r[1] as string, Convert.ToInt64(r[2]));
        await using var stream = r.GetStream(3);
        await consume(file, stream, ct);
        return true;
    }
}
