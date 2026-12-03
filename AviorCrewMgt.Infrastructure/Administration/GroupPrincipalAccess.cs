using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace AviorCrewMgt.Infrastructure.Administration;

public sealed partial class AccessDirectoryStore
{
    public async Task<bool> GroupScopesAvailableAsync(CancellationToken ct)
    {
        await using var db = OpenConnection();
        await db.OpenAsync(ct);
        using var cmd = new SqlCommand("SELECT OBJECT_ID(N'dbo.AviorCrewGroupPrincipalScope', N'U')", db);
        return await cmd.ExecuteScalarAsync(ct) is int;
    }

    public async Task<int[]?> GroupPrincipalSelectionAsync(int? groupId, string? userId, CancellationToken ct)
    {
        if (!await GroupScopesAvailableAsync(ct)) return null;

        await using var db = OpenConnection();
        await db.OpenAsync(ct);
        using var cmd = new SqlCommand("""
            SELECT s.PrincipalIds
            FROM dbo.AviorCrewGroupPrincipalScope s
            WHERE s.GroupId = @groupId OR EXISTS (
                SELECT 1 FROM dbo.ApplicationUserGroups m
                WHERE m.GroupId = s.GroupId AND m.UserId = @userId)
            """, db);
        cmd.Parameters.Add("@groupId", SqlDbType.Int).Value = (object?)groupId ?? DBNull.Value;
        cmd.Parameters.Add("@userId", SqlDbType.NVarChar, 128).Value = (object?)userId ?? DBNull.Value;
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;
        var ids = new SortedSet<int>();
        do
        {
            ids.UnionWith(JsonSerializer.Deserialize<int[]>(reader.GetString(0)) ?? []);
        } while (await reader.ReadAsync(ct));
        return ids.ToArray();
    }

    public async Task SaveGroupPrincipalsAsync(string actor, int id, int[] ids, string revision, CancellationToken ct)
    {
        await using var db = OpenConnection();
        await db.OpenAsync(ct);
        using var tx = db.BeginTransaction(IsolationLevel.Serializable);
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.Parameters.Add("@actor", SqlDbType.NVarChar, 128).Value = actor;
        cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
        cmd.Parameters.Add("@revision", SqlDbType.NVarChar, -1).Value = revision;
        cmd.Parameters.Add("@ids", SqlDbType.NVarChar, -1).Value = JsonSerializer.Serialize(ids.Distinct().Order());
        cmd.Parameters.Add("@principal", SqlDbType.Int);
        cmd.CommandText = "SELECT COUNT(*) FROM dbo.Principals WHERE PrincipalID=@principal";
        foreach (int principal in ids.Distinct())
        {
            cmd.Parameters["@principal"].Value = principal;
            if ((int)(await cmd.ExecuteScalarAsync(ct))! != 1)
                throw new ArgumentException("An approved principal no longer exists.");
        }
        cmd.CommandText = """
            IF NOT EXISTS(SELECT 1 FROM dbo.ApplicationUserGroups m JOIN dbo.Groups g ON g.Id=m.GroupId
                WHERE m.UserId=@actor AND g.Name='SuperAdmins')
                THROW 50001,'Administrator access has changed.',1;
            DECLARE @current nvarchar(max);
            SELECT @current=PrincipalIds FROM dbo.AviorCrewGroupPrincipalScope WHERE GroupId=@id;
            IF COALESCE(@current,N'inherit')<>@revision
                THROW 50006,'The scope changed. Review it again before saving.',1;
            IF @current IS NULL
                INSERT dbo.AviorCrewGroupPrincipalScope(GroupId,PrincipalIds) VALUES(@id,@ids);
            ELSE
                UPDATE dbo.AviorCrewGroupPrincipalScope SET PrincipalIds=@ids WHERE GroupId=@id;
            """;
        await cmd.ExecuteNonQueryAsync(ct);
        tx.Commit();
    }
}
