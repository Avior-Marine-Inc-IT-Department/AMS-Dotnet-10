using System.Data;
using AviorCrewMgt.Application.Authorization;
using AviorCrewMgt.Application.Crewing;
using Microsoft.Data.SqlClient;

namespace AviorCrewMgt.Infrastructure.Crewing;

internal sealed class CrewContractReader(IConfiguration configuration) : ICrewContractReader
{
    private readonly string connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("The DefaultConnection connection string is missing.");

    public async Task<ScopedCrewResult<CrewContractRecords>?> ReadAsync(
        int crewId, CrewListScope scope, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = CreateCommand(connection, crewId, scope);
        await connection.OpenAsync(ct);
        await using var row = await command.ExecuteReaderAsync(ct);
        if (!await row.ReadAsync(ct)) return null;

        var target = Target(row);
        var assignments = new Dictionary<int, CrewAssignment>();
        var contracts = new Dictionary<int, CrewContract>();
        var files = new Dictionary<int, List<CrewDocumentFile>>();
        do
        {
            if (row["CrewAssignmentID"] is int assignmentId && !assignments.ContainsKey(assignmentId))
                assignments.Add(assignmentId, Assignment(row));

            if (row["CrewContractID"] is not int contractId) continue;
            if (!contracts.ContainsKey(contractId))
            {
                files[contractId] = [];
                contracts.Add(contractId, Contract(row, files[contractId]));
            }
            if (row["ContractFileId"] is int) files[contractId].Add(FileMetadata(row));
        } while (await row.ReadAsync(ct));

        return new(target, new(assignments.Values.OrderByDescending(a => a.Id).ToArray(),
            contracts.Values.OrderByDescending(c => c.Id).ToArray()));
    }

    public async Task<bool> ReadFileAsync(int crewId, int contractId, int fileId, CrewListScope scope,
        Func<ScopedCrewResult<ContractAttachment>, Stream, CancellationToken, Task<bool>> consume,
        CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = CreateCommand(connection, crewId, scope, contractId, fileId);
        await connection.OpenAsync(ct);
        await using var row = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess | CommandBehavior.SingleRow, ct);
        if (!await row.ReadAsync(ct)) return false;

        // SequentialAccess requires the SELECT order, with the payload last.
        var target = Target(row);
        var attachment = new ContractAttachment(Contract(row, []), Assignment(row), FileMetadata(row));
        await using var stream = row.GetStream(row.GetOrdinal("Content"));
        return await consume(new(target, attachment), stream, ct);
    }

    private static SqlCommand CreateCommand(SqlConnection connection, int crewId, CrewListScope scope,
        int? contractId = null, int? fileId = null)
    {
        var command = connection.CreateCommand();
        command.Parameters.Add("@crewId", SqlDbType.Int).Value = crewId;
        if (fileId.HasValue)
        {
            command.Parameters.Add("@contractId", SqlDbType.Int).Value = contractId;
            command.Parameters.Add("@fileId", SqlDbType.Int).Value = fileId;
        }
        var principal = scope is CrewListScope.ForPrincipals ? "" : CrewScopeSql.EffectivePrincipal;
        command.CommandText = $"""
            WITH person AS (
                SELECT p.ID, p.EmploymentStatus, p.FleetID, accessScope.EffectivePrincipalID
                FROM dbo.People p
                {principal}
                {CrewScopeSql.Filter(command, scope)} AND p.ID = @crewId
            ), assignments AS (
                SELECT * FROM dbo.CrewAssignments WHERE CrewID = @crewId
            ), contracts AS (
                SELECT * FROM dbo.CrewContracts WHERE CrewID = @crewId
            )
            SELECT p.ID, p.EmploymentStatus, p.FleetID, p.EffectivePrincipalID,
                c.CrewContractID, c.CrewID AS ContractOwner, c.CrewAssignmentID AS LinkedId,
                {PlacementFields("c")}, c.ContractNo, c.Status, c.Remarks, c.DateSigned,
                c.StartofContract, c.EndofContract, c.ContractDuration,
                a.CrewAssignmentID, a.CrewID AS AssignmentOwner, {PlacementFields("a")},
                a.AviorStatus, a.DepDate, a.SignOnDate, a.DepConfirm, a.SignOffDate, a.ArvlDate,
                a.ArrConfirm, a.DepTravelTime, a.SeaTime, a.ArrTravelTime, a.WithContract,
                f.ContractFileId, f.FileName, f.ContentType, DATALENGTH(f.Content) AS FileLength
                {(fileId.HasValue ? ", f.Content" : "")}
            FROM person p
            LEFT JOIN (assignments a FULL JOIN contracts c
                ON a.CrewAssignmentID = c.CrewAssignmentID AND a.CrewID = c.CrewID)
                ON COALESCE(a.CrewID, c.CrewID) = p.ID
            {PlacementJoins("c")}
            {PlacementJoins("a")}
            LEFT JOIN dbo.ContractFiles f ON f.CrewContractID = c.CrewContractID
                AND c.FleetID = p.FleetID AND a.FleetID = p.FleetID
                AND c.PrincipalID = p.EffectivePrincipalID AND a.PrincipalID = p.EffectivePrincipalID
                AND ISNULL(c.Status, N'') <> N'NO CONTRACT' AND DATALENGTH(f.Content) > 0
            {(fileId.HasValue ? "WHERE c.CrewContractID = @contractId AND f.ContractFileId = @fileId" : "")}
            ORDER BY f.ContractFileId
            """;
        return command;
    }

    private static string PlacementFields(string x) => $"""
        {x}.FleetID AS {x}FleetId, {x}fl.FleetCode AS {x}Fleet,
        {x}.PrincipalID AS {x}PrincipalId, {x}pr.PrincipalCode AS {x}Principal,
        {x}.VesselID AS {x}VesselId, {x}v.VesselName AS {x}Vessel,
        {x}.RankID AS {x}RankId, {x}r.RankCode AS {x}Rank
        """;

    private static string PlacementJoins(string x) => $"""
        LEFT JOIN dbo.Fleets {x}fl ON {x}fl.FleetID = {x}.FleetID
        LEFT JOIN dbo.Principals {x}pr ON {x}pr.PrincipalID = {x}.PrincipalID
        LEFT JOIN dbo.Vessels {x}v ON {x}v.VesselID = {x}.VesselID
        LEFT JOIN dbo.Ranks {x}r ON {x}r.RankID = {x}.RankID
        """;

    private static ContractPlacement Placement(SqlDataReader row, string x) =>
        new(row[x + "FleetId"] as int?, row[x + "Fleet"] as string,
            row[x + "PrincipalId"] as int?, row[x + "Principal"] as string,
            row[x + "VesselId"] as int?, row[x + "Vessel"] as string,
            row[x + "RankId"] as int?, row[x + "Rank"] as string);

    private static CrewProfileTarget Target(SqlDataReader row) =>
        new((int)row["ID"], row["EmploymentStatus"] as string, row["FleetID"] as int?,
            row["EffectivePrincipalID"] as int?);

    private static CrewContract Contract(SqlDataReader row, IReadOnlyList<CrewDocumentFile> files) =>
        new((int)row["CrewContractID"], (int)row["ContractOwner"], row["LinkedId"] as int?, Placement(row, "c"),
            (int)row["ContractNo"], row["Status"] as string, row["Remarks"] as string, Date(row["DateSigned"]),
            Date(row["StartofContract"]), Date(row["EndofContract"]), (int)row["ContractDuration"], files);

    private static CrewAssignment Assignment(SqlDataReader row) =>
        new((int)row["CrewAssignmentID"], (int)row["AssignmentOwner"], Placement(row, "a"),
            row["AviorStatus"] as string, Date(row["DepDate"]), Date(row["SignOnDate"]), (bool)row["DepConfirm"],
            Date(row["SignOffDate"]), Date(row["ArvlDate"]), (bool)row["ArrConfirm"], (int)row["DepTravelTime"],
            (int)row["SeaTime"], (int)row["ArrTravelTime"], (bool)row["WithContract"]);

    private static DateOnly? Date(object value) => value is DateTime date ? DateOnly.FromDateTime(date) : null;

    private static CrewDocumentFile FileMetadata(SqlDataReader row) =>
        new((int)row["ContractFileId"], row["FileName"] as string, row["ContentType"] as string, (long)row["FileLength"]);
}
