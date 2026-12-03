using System.Data;
using Microsoft.Data.SqlClient;
using AviorCrewMgt.Application.Administration;

namespace AviorCrewMgt.Infrastructure.Administration;

public sealed partial class AccessDirectoryStore
{
    public async Task<List<DirectoryEntry>> PrincipalsAsync(CancellationToken ct)
    {
        await using var db=OpenConnection();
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
        await using var db=OpenConnection();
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

    public async Task SetPrincipalsAsync(string actor,string user,bool restricted,int[] ids,string revision,CancellationToken ct)
    {
        await using var db=OpenConnection();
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
}
