using System.Data;
using AviorCrewMgt.Application.Authorization;
using Microsoft.Data.SqlClient;

namespace AviorCrewMgt.Infrastructure.Identity;

internal sealed class SuperAdminAccessReader(IConfiguration configuration) : ISuperAdminAccessReader
{
    public async Task<bool> IsSuperAdminAsync(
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
            SELECT CAST(
                CASE WHEN EXISTS (
                    SELECT 1
                    FROM dbo.ApplicationUserGroups AS membership
                    INNER JOIN dbo.Groups AS userGroup
                        ON userGroup.Id = membership.GroupId
                    WHERE membership.UserId = @userId
                      AND userGroup.Name = N'SuperAdmins'
                ) THEN 1 ELSE 0 END
            AS bit);
            """;

        command.Parameters.Add("@userId", SqlDbType.NVarChar, 128).Value = userId;

        return (bool)(await command.ExecuteScalarAsync(cancellationToken))!;
    }
}
