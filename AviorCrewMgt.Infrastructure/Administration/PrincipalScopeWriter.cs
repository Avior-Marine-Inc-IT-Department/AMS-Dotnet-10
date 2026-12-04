using System.Data;
using Microsoft.Data.SqlClient;
using AviorCrewMgt.Application.Administration;
using System.Text.Json;

namespace AviorCrewMgt.Infrastructure.Administration;

internal sealed class PrincipalScopeWriter(AccessConnectionFactory connections) : IPrincipalScopeWriter
{
    public async Task SetPrincipalsAsync(string actor,string user,bool restricted,int[] ids,string revision,CancellationToken ct)
    {
        await using var db=connections.Create();
        await db.OpenAsync(ct);
        using var tx=db.BeginTransaction(IsolationLevel.Serializable);
        using var cmd=db.CreateCommand(); cmd.Transaction=tx;
        cmd.Parameters.AddWithValue("@actor",actor);
        cmd.Parameters.AddWithValue("@id",user);
        cmd.Parameters.AddWithValue("@revision",revision);
        cmd.CommandText="""
            IF NOT EXISTS(SELECT 1 FROM dbo.ApplicationUserGroups m JOIN dbo.Groups g ON g.Id=m.GroupId WHERE m.UserId=@actor AND g.Name='SuperAdmins')
                THROW 50001,'Administrator access changed.',1;
            IF NOT EXISTS(SELECT 1 FROM dbo.AspNetUsers WHERE Id=@id) THROW 50005,'Unknown account.',1;
            DECLARE @current nvarchar(max)='inherit';
            IF EXISTS(SELECT 1 FROM dbo.AspNetUserClaims WHERE User_Id=@id AND ClaimType='AviorCrewMgt.PrincipalBoundary')
                SELECT @current='restricted'+(SELECT DISTINCT ','+ClaimValue FROM dbo.AspNetUserClaims
                    WHERE User_Id=@id AND ClaimType='AviorCrewMgt.PrincipalBoundary' AND ClaimValue<>'restricted'
                    ORDER BY ','+ClaimValue FOR XML PATH(''));
            IF @current<>@revision THROW 50006,'Another administrator changed this scope. Review the current selection.',1;
            DELETE dbo.AspNetUserClaims WHERE User_Id=@id AND ClaimType='AviorCrewMgt.PrincipalBoundary';
            """;
        await cmd.ExecuteNonQueryAsync(ct);
        if(restricted)
        {
            cmd.CommandText="INSERT dbo.AspNetUserClaims(User_Id,ClaimType,ClaimValue) VALUES(@id,'AviorCrewMgt.PrincipalBoundary','restricted')";
            await cmd.ExecuteNonQueryAsync(ct);
            cmd.Parameters.Add("@principal",SqlDbType.Int);
            cmd.CommandText="""
                IF NOT EXISTS(SELECT 1 FROM dbo.Principals WHERE PrincipalID=@principal) THROW 50007,'Unknown principal.',1;
                INSERT dbo.AspNetUserClaims(User_Id,ClaimType,ClaimValue) VALUES(@id,'AviorCrewMgt.PrincipalBoundary',CONVERT(nvarchar(12),@principal));
                """;
            foreach(int principal in ids.Distinct())
            {
                cmd.Parameters["@principal"].Value=principal;
                await cmd.ExecuteNonQueryAsync(ct);
            }
        }
        tx.Commit();
    }

    public async Task SaveGroupPrincipalsAsync(string actor, int id, int[] ids, string revision, CancellationToken ct)
    {
        await using var db = connections.Create();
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
