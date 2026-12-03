using System.Data;
using AviorCrewMgt.Application.Administration;
using Microsoft.Data.SqlClient;

namespace AviorCrewMgt.Infrastructure.Administration;

public sealed partial class AccessDirectoryStore(IConfiguration configuration)
{
    private SqlConnection OpenConnection() => new(configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("DefaultConnection is missing."));

    public async Task<AccessDirectory> ReadAsync(string section, string? selected, CancellationToken ct)
    {
        var source = section switch
        {
            "users" => "SELECT Id, UserName FROM dbo.AspNetUsers ORDER BY UserName, Id",
            "groups" => "SELECT CONVERT(nvarchar(128),Id), Name FROM dbo.Groups ORDER BY Name, Id",
            "roles" => "SELECT Id, Name FROM dbo.AspNetRoles ORDER BY Name, Id",
            _ => throw new ArgumentException("Unknown directory.")
        };
        await using var db = OpenConnection();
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

    public async Task ChangeAsync(string actor, string operation, string target, string related, bool assign, CancellationToken ct)
    {
        await using var db = OpenConnection();
        await db.OpenAsync(ct);
        using var tx = db.BeginTransaction(IsolationLevel.Serializable);
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.Parameters.AddWithValue("@actor", actor);
        cmd.Parameters.AddWithValue("@target", target);
        cmd.Parameters.AddWithValue("@related", related);
        cmd.Parameters.AddWithValue("@assign", assign);
        const string authorize = """
            IF NOT EXISTS(SELECT 1 FROM dbo.ApplicationUserGroups m JOIN dbo.Groups g ON g.Id=m.GroupId
                WHERE m.UserId=@actor AND g.Name='SuperAdmins') THROW 50001,'Administrator access has changed.',1;
            """;
        var mutation = operation switch
        {
            "user-group" => """
                DECLARE @gid int=CONVERT(int,@related);
                IF @assign=1
                    INSERT dbo.AspNetUserClaims(User_Id,ClaimType,ClaimValue)
                    SELECT @target,'AviorCrewMgt.DirectRole',r.RoleId FROM dbo.ApplicationRoleGroups r
                    JOIN dbo.AspNetUserRoles u ON u.UserId=@target AND u.RoleId=r.RoleId
                    WHERE r.GroupId=@gid AND NOT EXISTS(SELECT 1 FROM dbo.ApplicationUserGroups g JOIN dbo.ApplicationRoleGroups gr ON gr.GroupId=g.GroupId WHERE g.UserId=@target AND gr.RoleId=r.RoleId)
                    AND NOT EXISTS(SELECT 1 FROM dbo.AspNetUserClaims c WHERE c.User_Id=@target AND c.ClaimType='AviorCrewMgt.DirectRole' AND c.ClaimValue=r.RoleId);
                IF @assign=1 AND NOT EXISTS(SELECT 1 FROM dbo.ApplicationUserGroups WHERE GroupId=@gid AND UserId=@target)
                    INSERT dbo.ApplicationUserGroups(UserId,GroupId) VALUES(@target,@gid);
                IF @assign=0 AND EXISTS(SELECT 1 FROM dbo.Groups WHERE Id=@gid AND Name='SuperAdmins')
                    AND NOT EXISTS(SELECT 1 FROM dbo.ApplicationUserGroups WHERE GroupId=@gid AND UserId<>@target)
                    THROW 50002,'Keep at least one SuperAdmin account.',1;
                IF @assign=0 AND NOT EXISTS(SELECT 1 FROM dbo.ApplicationUserGroups WHERE UserId=@target AND GroupId=@gid) RETURN;
                IF @assign=0 DELETE dbo.ApplicationUserGroups WHERE UserId=@target AND GroupId=@gid;
                INSERT dbo.AspNetUserRoles(UserId,RoleId)
                    SELECT @target,r.RoleId FROM dbo.ApplicationRoleGroups r WHERE @assign=1 AND r.GroupId=@gid
                    AND NOT EXISTS(SELECT 1 FROM dbo.AspNetUserRoles u WHERE u.UserId=@target AND u.RoleId=r.RoleId);
                DELETE u FROM dbo.AspNetUserRoles u JOIN dbo.ApplicationRoleGroups r ON r.RoleId=u.RoleId
                    WHERE @assign=0 AND u.UserId=@target AND r.GroupId=@gid
                    AND NOT EXISTS(SELECT 1 FROM dbo.AspNetUserClaims c WHERE c.User_Id=u.UserId AND c.ClaimType='AviorCrewMgt.DirectRole' AND c.ClaimValue=u.RoleId)
                    AND NOT EXISTS(SELECT 1 FROM dbo.ApplicationUserGroups m JOIN dbo.ApplicationRoleGroups gr
                        ON gr.GroupId=m.GroupId WHERE m.UserId=u.UserId AND gr.RoleId=u.RoleId);
                """,
            "group-role" => """
                DECLARE @gid int=CONVERT(int,@target);
                IF @assign=1
                    INSERT dbo.AspNetUserClaims(User_Id,ClaimType,ClaimValue)
                    SELECT m.UserId,'AviorCrewMgt.DirectRole',@related FROM dbo.ApplicationUserGroups m JOIN dbo.AspNetUserRoles u ON u.UserId=m.UserId AND u.RoleId=@related
                    WHERE m.GroupId=@gid AND NOT EXISTS(SELECT 1 FROM dbo.ApplicationUserGroups g JOIN dbo.ApplicationRoleGroups gr ON gr.GroupId=g.GroupId WHERE g.UserId=m.UserId AND gr.RoleId=@related)
                    AND NOT EXISTS(SELECT 1 FROM dbo.AspNetUserClaims c WHERE c.User_Id=m.UserId AND c.ClaimType='AviorCrewMgt.DirectRole' AND c.ClaimValue=@related);
                IF @assign=1 AND NOT EXISTS(SELECT 1 FROM dbo.ApplicationRoleGroups WHERE GroupId=@gid AND RoleId=@related)
                    INSERT dbo.ApplicationRoleGroups(GroupId,RoleId) VALUES(@gid,@related);
                IF @assign=0 AND NOT EXISTS(SELECT 1 FROM dbo.ApplicationRoleGroups WHERE GroupId=@gid AND RoleId=@related) RETURN;
                IF @assign=0 DELETE dbo.ApplicationRoleGroups WHERE GroupId=@gid AND RoleId=@related;
                INSERT dbo.AspNetUserRoles(UserId,RoleId)
                    SELECT m.UserId,@related FROM dbo.ApplicationUserGroups m WHERE @assign=1 AND m.GroupId=@gid
                    AND NOT EXISTS(SELECT 1 FROM dbo.AspNetUserRoles u WHERE u.UserId=m.UserId AND u.RoleId=@related);
                DELETE u FROM dbo.AspNetUserRoles u JOIN dbo.ApplicationUserGroups m ON m.UserId=u.UserId
                    WHERE @assign=0 AND m.GroupId=@gid AND u.RoleId=@related
                    AND NOT EXISTS(SELECT 1 FROM dbo.AspNetUserClaims c WHERE c.User_Id=u.UserId AND c.ClaimType='AviorCrewMgt.DirectRole' AND c.ClaimValue=u.RoleId)
                    AND NOT EXISTS(SELECT 1 FROM dbo.ApplicationUserGroups a JOIN dbo.ApplicationRoleGroups r
                        ON r.GroupId=a.GroupId WHERE a.UserId=u.UserId AND r.RoleId=u.RoleId);
                """,
            "user-role" => """
                IF @assign=0 AND EXISTS(SELECT 1 FROM dbo.ApplicationUserGroups m JOIN dbo.ApplicationRoleGroups r
                    ON r.GroupId=m.GroupId WHERE m.UserId=@target AND r.RoleId=@related)
                    THROW 50003,'This role is supplied by a group. Edit the group assignment first.',1;
                IF @assign=0 DELETE dbo.AspNetUserClaims WHERE User_Id=@target AND ClaimType='AviorCrewMgt.DirectRole' AND ClaimValue=@related;
                IF @assign=0 DELETE dbo.AspNetUserRoles WHERE UserId=@target AND RoleId=@related;
                ELSE IF NOT EXISTS(SELECT 1 FROM dbo.AspNetUserRoles WHERE UserId=@target AND RoleId=@related)
                    INSERT dbo.AspNetUserRoles(UserId,RoleId) VALUES(@target,@related);
                """,
            "create-group" => """
                IF EXISTS(SELECT 1 FROM dbo.Groups WHERE Name=@target) THROW 50004,'Group already exists.',1;
                INSERT dbo.Groups(Name) VALUES(@target);
                """,
            "create-role" => """
                IF EXISTS(SELECT 1 FROM dbo.AspNetRoles WHERE Name=@target) THROW 50004,'Role already exists.',1;
                INSERT dbo.AspNetRoles(Id,Name,Discriminator) VALUES(CONVERT(nvarchar(128),NEWID()),@target,'ApplicationRole');
                """,
            _ => throw new ArgumentException("Unknown operation.")
        };
        cmd.CommandText = authorize + "\n" + mutation;
        await cmd.ExecuteNonQueryAsync(ct);
        tx.Commit();
    }

    public async Task<List<string>> GetAccessNamesAsync(string userId, CancellationToken ct)
    {
        await using var db = OpenConnection();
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
}
