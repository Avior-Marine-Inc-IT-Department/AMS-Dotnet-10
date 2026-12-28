using System.Data;
using AviorCrewMgt.Application.Authorization;
using AviorCrewMgt.Application.Crewing;
using Microsoft.Data.SqlClient;

namespace AviorCrewMgt.Infrastructure.Crewing;

internal sealed class CrewBeneficiaryReader(IConfiguration configuration) : ICrewBeneficiaryReader
{
    private readonly string connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Missing DefaultConnection.");

    private static string Person(SqlCommand command, int crewId, CrewListScope scope)
    {
        command.Parameters.Add("@crewId", SqlDbType.Int).Value = crewId;
        var principal = scope is CrewListScope.ForPrincipals ? "accessScope.EffectivePrincipalID" : "NULL";
        return $"""
            SELECT p.ID, p.EmploymentStatus, p.FleetID, {principal} AS EffectivePrincipalID
            FROM dbo.People p
            {CrewScopeSql.Filter(command, scope)} AND p.ID = @crewId
            """;
    }

    private static CrewProfileTarget Target(SqlDataReader row) =>
        new(row.GetInt32(0), row[1] as string, row[2] as int?, row[3] as int?);

    public async Task<ScopedCrewResult<CrewBeneficiaryRecords>?> ReadAsync(
        int crewId, CrewListScope scope, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        // Independent result sets avoid multiplying instructions by beneficiary count.
        command.CommandText = $"""
            WITH person AS ({Person(command, crewId, scope)})
            SELECT p.ID, p.EmploymentStatus, p.FleetID, p.EffectivePrincipalID, f.FleetCode
            FROM person p LEFT JOIN dbo.Fleets f ON f.FleetID = p.FleetID;
            IF @@ROWCOUNT = 0 RETURN;

            SELECT CrewBackgroundID, CrewID, BenLasttName, BenFirstName, BenMiddleName, BenBday,
                BenSex, Relationship, Address, ContactNumber, ForOwwa, ForPhilHealth,
                ContactPerson, ContactRelationship, ContactAddress, ContactMobile
            FROM dbo.CrewBackgrounds WHERE CrewID = @crewId ORDER BY CrewBackgroundID;

            SELECT CrewPayID, CrewID, AllotNumber, AllotName, CrewRelationship, AllotAddress, ContactNo,
                BankName, CAST(CASE WHEN NULLIF(LTRIM(RTRIM(AccountNo)), N'') IS NULL THEN 0 ELSE 1 END AS bit),
                AllotType, Amount, RegularAllotment, ExtraAllotment, EmergencyAllotment, TotalAllotment
            FROM dbo.CrewPayrolls WHERE CrewID = @crewId ORDER BY CrewPayID;
            """;
        await connection.OpenAsync(ct);
        await using var r = await command.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) return null;
        var target = Target(r);
        string? Text(int index) => r[index] as string;
        bool fleetC = string.Equals(Text(4)?.Trim(), "FLEETC", StringComparison.OrdinalIgnoreCase);
        var beneficiaries = new List<CrewBeneficiary>();
        var instructions = new List<AllotmentInstruction>();
        await r.NextResultAsync(ct);
        while (await r.ReadAsync(ct))
        {
            beneficiaries.Add(new(r.GetInt32(0), r.GetInt32(1), Text(2), Text(3), Text(4),
                r[5] is DateTime birth ? DateOnly.FromDateTime(birth) : null, Text(6), Text(7), Text(8), Text(9),
                r.GetBoolean(10), r.GetBoolean(11), new(Text(12), Text(13), Text(14), Text(15))));
        }
        await r.NextResultAsync(ct);
        while (await r.ReadAsync(ct))
        {
            instructions.Add(new(r.GetInt32(0), r.GetInt32(1), r.GetInt32(2), Text(3), Text(4), Text(5),
                Text(6), Text(7), r.GetBoolean(8), Text(9), r.GetDecimal(10), r.GetDecimal(11),
                r.GetDecimal(12), r.GetDecimal(13), r.GetDecimal(14)));
        }
        return new(target, new(beneficiaries, instructions, fleetC));
    }

    public async Task<ScopedCrewResult<AllotmentAccount>?> ReadAccountAsync(
        int crewId, int instructionId, CrewListScope scope, CancellationToken ct)
    {
        if (!CrewProfileAccess.CanRevealAllotmentAccount(scope)) return null;
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.Parameters.Add("@instructionId", SqlDbType.Int).Value = instructionId;
        command.CommandText = $"""
            WITH person AS ({Person(command, crewId, scope)})
            SELECT p.ID, p.EmploymentStatus, p.FleetID, p.EffectivePrincipalID, a.CrewID, a.CrewPayID, a.AccountNo
            FROM person p JOIN dbo.CrewPayrolls a ON a.CrewID = p.ID
            WHERE a.CrewPayID = @instructionId AND NULLIF(LTRIM(RTRIM(a.AccountNo)), N'') IS NOT NULL
            """;
        await connection.OpenAsync(ct);
        await using var row = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, ct);
        if (!await row.ReadAsync(ct)) return null;
        return new(Target(row), new(row.GetInt32(4), row.GetInt32(5), row.GetString(6)));
    }
}
