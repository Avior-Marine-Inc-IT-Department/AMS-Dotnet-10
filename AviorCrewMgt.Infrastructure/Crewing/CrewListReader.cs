using System.Data;
using AviorCrewMgt.Application.Authorization;
using Microsoft.Data.SqlClient;

namespace AviorCrewMgt.Infrastructure.Crewing;

internal sealed record CrewListRow(
    int Id,
    string LastName,
    string FirstName,
    string MiddleName,
    int? FleetId,
    string? EmploymentStatus);

internal sealed class CrewListReader(IConfiguration configuration)
{
    public async Task<IReadOnlyList<CrewListRow>> ReadAsync(
        CrewListScope scope,
        CancellationToken cancellationToken)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "The DefaultConnection connection string is missing.");

        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();

        const string selectColumns = """
            SELECT ID, LastName, FirstName, MiddleName, FleetID, EmploymentStatus
            FROM dbo.People
            """;

        const string orderByName = " ORDER BY LastName, FirstName, MiddleName, ID";

        switch (scope)
        {
            case CrewListScope.AllCrew:
                command.CommandText = selectColumns + orderByName;
                break;

            case CrewListScope.ActiveCrewInFleet fleet:
                command.CommandText = selectColumns
                    + " WHERE FleetID = @fleetId AND EmploymentStatus = N'ACTIVE'"
                    + orderByName;

                command.Parameters.Add("@fleetId", SqlDbType.Int).Value = fleet.FleetId;
                break;

            case CrewListScope.ActiveCrewAcrossFleets:
                command.CommandText = selectColumns
                    + " WHERE EmploymentStatus = N'ACTIVE' AND FleetID IS NOT NULL"
                    + orderByName;
                break;

            case CrewListScope.ForPrincipals principal:
                var parameters = new List<string>();
                foreach (var id in principal.Selection.PrincipalIds)
                {
                    var name = "@p" + parameters.Count;
                    command.Parameters.Add(name, SqlDbType.Int).Value = id;
                    parameters.Add(name);
                }
                command.CommandText = selectColumns + """

                     WHERE EmploymentStatus=N'ACTIVE' AND FleetID IS NOT NULL
                       AND (@boundaryFleet IS NULL OR FleetID=@boundaryFleet)
                       AND CASE WHEN AviorStatus IN (N'ON-BOARD',N'ASSIGNED') THEN PrincipalID ELSE (
                           SELECT TOP (1) c.PrincipalID FROM dbo.CrewContracts c
                           JOIN dbo.CrewAssignments a ON a.CrewAssignmentID=c.CrewAssignmentID AND a.CrewID=c.CrewID
                           CROSS APPLY (SELECT MAX(d) AS eventDate FROM (VALUES(a.SignOnDate),(a.SignOffDate)) dates(d)) e
                           WHERE c.CrewID=People.ID AND e.eventDate IS NOT NULL
                           ORDER BY e.eventDate DESC,c.CrewContractID DESC
                       ) END IN (
                    """ + string.Join(",", parameters) + ")" + orderByName;
                command.Parameters.Add("@boundaryFleet", SqlDbType.Int).Value =
                    (object?)principal.Selection.FleetId ?? DBNull.Value;
                break;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(scope), "Unsupported crew list scope.");
        }

        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var rows = new List<CrewListRow>();

        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new CrewListRow(
                Id: reader.GetInt32(0),
                LastName: reader.GetString(1),
                FirstName: reader.GetString(2),
                MiddleName: reader.GetString(3),
                FleetId: reader.IsDBNull(4) ? null : reader.GetInt32(4),
                EmploymentStatus: reader.IsDBNull(5) ? null : reader.GetString(5)));
        }

        return rows;
    }
}