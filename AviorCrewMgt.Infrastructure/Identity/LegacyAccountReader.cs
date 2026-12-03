using System.Data;
using Microsoft.Data.SqlClient;

namespace AviorCrewMgt.Infrastructure.Identity;

internal sealed record LegacyLoginAccount(
    string Id,
    string UserName,
    string? PasswordHash);

internal sealed class LegacyAccountReader(IConfiguration configuration)
{
    public async Task<LegacyLoginAccount?> FindByUserNameAsync(
        string userName,
        CancellationToken cancellationToken)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "The DefaultConnection connection string is missing.");

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT TOP (2) Id, UserName, PasswordHash
            FROM dbo.AspNetUsers
            WHERE UserName = @userName;
            """;

        command.Parameters.Add("@userName", SqlDbType.NVarChar, -1).Value = userName;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        var account = new LegacyLoginAccount(
            Id: reader.GetString(0),
            UserName: reader.GetString(1),
            PasswordHash: reader.IsDBNull(2) ? null : reader.GetString(2));

        if (await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return account;
    }
}