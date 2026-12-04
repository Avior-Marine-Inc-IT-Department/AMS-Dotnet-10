using System.Data;
using Microsoft.Data.SqlClient;
using AviorCrewMgt.Application.Authorization;

namespace AviorCrewMgt.Infrastructure.Identity;

internal sealed class OperationsFleetReader(IConfiguration configuration) : IOperationsFleetReader
{
    public async Task<OperationsFleetAssignment> FindAssignmentAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "The DefaultConnection connection string is missing.");

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT TOP (2) fleet.FleetID
            FROM dbo.ApplicationUserGroups AS membership
            INNER JOIN dbo.Groups AS userGroup
                ON userGroup.Id = membership.GroupId
            LEFT JOIN dbo.Fleets AS fleet
                ON UPPER(userGroup.Name) = UPPER(fleet.FleetCode)
            WHERE membership.UserId = @userId
              AND userGroup.Name IN
                  (N'FleetA', N'FleetB', N'FleetC', N'FleetD',
                   N'FleetE', N'FleetF', N'FleetG');
            """;

        command.Parameters.Add("@userId", SqlDbType.NVarChar, 128).Value = userId;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var matchedFleetIds = new List<int?>(2);

        while (await reader.ReadAsync(cancellationToken))
        {
            matchedFleetIds.Add(reader.IsDBNull(0) ? null : reader.GetInt32(0));
        }

        return OperationsFleetAssignment.FromMemberships(matchedFleetIds);
    }
}
