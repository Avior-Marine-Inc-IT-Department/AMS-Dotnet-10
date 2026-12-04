using System.Data;
using Microsoft.Data.SqlClient;
using AviorCrewMgt.Application.Administration;
using AviorCrewMgt.Application.Authorization;
using System.Text.Json;

namespace AviorCrewMgt.Infrastructure.Administration;

internal sealed class AccessDirectoryReader(AccessConnectionFactory connections) : IAccessDirectoryReader, ICrewAccessReader
{
    public async Task<AccessDirectory> ReadAsync(string section, string? selected, CancellationToken ct)
    {
        var source = section switch
        {
            "users" => "SELECT Id, UserName FROM dbo.AspNetUsers ORDER BY UserName, Id",
            "groups" => "SELECT CONVERT(nvarchar(128),Id), Name FROM dbo.Groups ORDER BY Name, Id",
            "roles" => "SELECT Id, Name FROM dbo.AspNetRoles ORDER BY Name, Id",
            _ => throw new ArgumentException("Unknown directory.")
        };
        await using var db = connections.Create();
        await db.OpenAsync(ct);
        using var catalog = new SqlCommand(source, db);
        var entries = new List<DirectoryEntry>();
        await using (var reader = await catalog.ExecuteReaderAsync(ct))
            while (await reader.ReadAsync(ct))
                entries.Add(new(reader.GetString(0), reader.IsDBNull(1) ? "(unnamed)" : reader.GetString(1)));
        var target = entries.Find(x => x.Id == selected);
        async Task<List<AssignmentEntry>> Links(string sql)
        {
            using var cmd = new SqlCommand(sql, db);
            cmd.Parameters.AddWithValue("@id", target!.Id);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            var items = new List<AssignmentEntry>();
            while (await reader.ReadAsync(ct))
                items.Add(new(reader.GetString(0), reader.IsDBNull(1) ? "(unnamed)" : reader.GetString(1), reader.GetInt32(2) == 1));
            return items;
        }
        List<AssignmentEntry> groups = [], roles = [], members = [];
        if (target != null && section == "users")
        {
            groups = await Links("SELECT CONVERT(nvarchar(128),g.Id),g.Name,CASE WHEN m.UserId IS NULL THEN 0 ELSE 1 END FROM dbo.Groups g LEFT JOIN dbo.ApplicationUserGroups m ON m.GroupId=g.Id AND m.UserId=@id ORDER BY g.Name");
            roles = await Links("SELECT r.Id,r.Name,CASE WHEN m.UserId IS NULL THEN 0 ELSE 1 END FROM dbo.AspNetRoles r LEFT JOIN dbo.AspNetUserRoles m ON m.RoleId=r.Id AND m.UserId=@id ORDER BY r.Name");
        }
        if (target != null && section == "groups")
        {
            roles = await Links("SELECT r.Id,r.Name,CASE WHEN m.GroupId IS NULL THEN 0 ELSE 1 END FROM dbo.AspNetRoles r LEFT JOIN dbo.ApplicationRoleGroups m ON m.RoleId=r.Id AND m.GroupId=CONVERT(int,@id) ORDER BY r.Name");
            members = await Links("SELECT u.Id,u.UserName,1 FROM dbo.AspNetUsers u JOIN dbo.ApplicationUserGroups m ON m.UserId=u.Id WHERE m.GroupId=CONVERT(int,@id) ORDER BY u.UserName");
        }
        if (target != null && section == "roles")
        {
            groups = await Links("SELECT CONVERT(nvarchar(128),g.Id),g.Name,CASE WHEN m.RoleId IS NULL THEN 0 ELSE 1 END FROM dbo.Groups g LEFT JOIN dbo.ApplicationRoleGroups m ON m.GroupId=g.Id AND m.RoleId=@id ORDER BY g.Name");
            members = await Links("SELECT u.Id,u.UserName,1 FROM dbo.AspNetUsers u JOIN dbo.AspNetUserRoles m ON m.UserId=u.Id WHERE m.RoleId=@id ORDER BY u.UserName");
        }
        return new(section, entries, target, groups, roles, members);
    }

    public async Task<List<DirectoryEntry>> PrincipalsAsync(CancellationToken ct)
    {
        await using var db=connections.Create();
        await db.OpenAsync(ct);
        using var cmd=new SqlCommand("""
            SELECT CONVERT(nvarchar(12),p.PrincipalID), CONCAT(p.PrincipalName,' · ',p.PrincipalID,' · ',f.FleetCode,' · ',p.Status)
            FROM dbo.Principals p LEFT JOIN dbo.Fleets f ON f.FleetID=p.FleetID ORDER BY f.FleetCode,p.PrincipalName,p.PrincipalID
            """,db);
        var result=new List<DirectoryEntry>();
        await using var reader=await cmd.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync(ct)) result.Add(new(reader.GetString(0),reader.GetString(1)));
        return result;
    }

    public async Task<int[]?> PrincipalSelectionAsync(string id,CancellationToken ct)
    {
        await using var db=connections.Create();
        await db.OpenAsync(ct);
        using var cmd=new SqlCommand("SELECT ClaimValue FROM dbo.AspNetUserClaims WHERE User_Id=@id AND ClaimType='AviorCrewMgt.PrincipalBoundary'",db);
        cmd.Parameters.AddWithValue("@id",id);
        await using var reader=await cmd.ExecuteReaderAsync(ct);
        var ids=new SortedSet<int>();
        bool restricted=false;
        while(await reader.ReadAsync(ct))
        {
            restricted=true;
            if(!reader.IsDBNull(0) && int.TryParse(reader.GetString(0),out int principal)) ids.Add(principal);
        }
        return restricted ? ids.ToArray() : null;
    }

    public async Task<bool> GroupScopesAvailableAsync(CancellationToken ct)
    {
        await using var db = connections.Create();
        await db.OpenAsync(ct);
        using var cmd = new SqlCommand("SELECT OBJECT_ID(N'dbo.AviorCrewGroupPrincipalScope', N'U')", db);
        return await cmd.ExecuteScalarAsync(ct) is int;
    }

    public async Task<int[]?> GroupPrincipalSelectionAsync(int? groupId, string? userId, CancellationToken ct)
    {
        if (!await GroupScopesAvailableAsync(ct)) return null;

        await using var db = connections.Create();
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

    public async Task<List<string>> GetAccessNamesAsync(string userId, CancellationToken ct)
    {
        await using var db = connections.Create();
        await db.OpenAsync(ct);
        using var cmd = new SqlCommand("""
            SELECT g.Name FROM dbo.ApplicationUserGroups m JOIN dbo.Groups g ON g.Id=m.GroupId WHERE m.UserId=@id AND g.Name IN ('Noatun','Hydra','Boomsma','Yokohama')
            UNION SELECT r.Name FROM dbo.AspNetUserRoles m JOIN dbo.AspNetRoles r ON r.Id=m.RoleId WHERE m.UserId=@id
            UNION SELECT r.Name FROM dbo.ApplicationUserGroups m JOIN dbo.ApplicationRoleGroups a ON a.GroupId=m.GroupId
                  JOIN dbo.AspNetRoles r ON r.Id=a.RoleId WHERE m.UserId=@id
            """, db);
        cmd.Parameters.AddWithValue("@id",userId);
        var names = new List<string>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync(ct))
            if(!reader.IsDBNull(0)) names.Add(reader.GetString(0));
        return names;
    }

    public Task<int[]?> InheritedPrincipalSelectionAsync(string userId, CancellationToken ct) =>
        GroupPrincipalSelectionAsync(null, userId, ct);
}
