using System.Data;
using System.Security.Cryptography;
using AviorCrewMgt.Application.Crewing.Writes;
using Microsoft.Data.SqlClient;
using SkiaSharp;
using F = AviorCrewMgt.Application.Crewing.Writes.CrewChangedField;

namespace AviorCrewMgt.Infrastructure.Crewing;

internal sealed class ProfilePhotoDecoder : IPhotoDecoder
{
    public byte[]? Clean(byte[] bytes)
    {
        using var input = new SKMemoryStream(bytes);
        using var codec = SKCodec.Create(input);
        if (codec == null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png)
            || codec.Info.Width is <= 0 or > 4096 || codec.Info.Height is <= 0 or > 4096) return null;
        using var bitmap = new SKBitmap(new SKImageInfo(codec.Info.Width, codec.Info.Height));
        if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success) return null;
        using var output = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return output?.Size <= 5242880 ? output.ToArray() : null;
    }
}

internal sealed partial class CrewWriteStore
{
    private sealed partial class Transaction
    {
        // Only application enum constants can become column names.
        private static readonly F[] Columns = Enum.GetValues<F>().Where(f =>
            f == F.Age || PersonalRules.Group(f) != null && f != F.Photo).ToArray();

        private SqlCommand ForPerson(string sql, int id)
        {
            var cmd = Command(sql);
            cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
            return cmd;
        }

        public async Task<bool> ReadyAsync(CancellationToken ct)
        {
            using var cmd = Command("SELECT OBJECT_ID(N'dbo.AviorCrewWriteAudit',N'U')");
            return await cmd.ExecuteScalarAsync(ct) is int;
        }

        public async Task<IReadOnlyList<ProfileChoice>> ChoicesAsync(F field, CancellationToken ct)
        {
            using var cmd = Command(field switch
            {
                F.FleetID => "SELECT FleetID,COALESCE(FleetName,FleetCode) FROM dbo.Fleets ORDER BY 2",
                F.RankID => "SELECT RankID,COALESCE(RankName,RankCode) FROM dbo.Ranks ORDER BY 2",
                F.PrincipalID => "SELECT PrincipalID,PrincipalName FROM dbo.Principals ORDER BY 2",
                F.VesselID => "SELECT VesselID,VesselName FROM dbo.Vessels ORDER BY 2",
                F.Remarks => "SELECT DocTypeID,DocTypeName FROM dbo.DocTypes WHERE DocCategoryID=3 ORDER BY 2",
                _ => throw new ArgumentOutOfRangeException(nameof(field))
            });
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            var items = new List<ProfileChoice>();
            while (await reader.ReadAsync(ct))
                if (reader[1] is string name) items.Add(new(reader.GetInt32(0), name));
            return items;
        }

        public async Task<IReadOnlyList<int>> BrokenLinksAsync(string actor, CancellationToken ct)
        {
            var access = await AccessAsync(actor, ct);
            if (access.Scope is not AviorCrewMgt.Application.Authorization.CrewListScope.AllCrew) return [];
            using var cmd = Command("""
                SELECT c.CrewID FROM dbo.CrewContracts c LEFT JOIN dbo.CrewAssignments a
                    ON a.CrewAssignmentID=c.CrewAssignmentID AND a.CrewID=c.CrewID
                    WHERE a.CrewID IS NULL AND c.CrewID IS NOT NULL
                UNION
                SELECT a.CrewID FROM dbo.CrewAssignments a LEFT JOIN dbo.CrewContracts c
                    ON a.CrewAssignmentID=c.CrewAssignmentID AND c.CrewID=a.CrewID
                    WHERE c.CrewID IS NULL AND a.CrewID IS NOT NULL
                ORDER BY 1
                """);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            var ids = new List<int>();
            while (await reader.ReadAsync(ct)) ids.Add(reader.GetInt32(0));
            return ids;
        }

        public async Task<PersonalSnapshot> ReadAsync(int id, bool photo, CancellationToken ct)
        {
            using var cmd = ForPerson("SELECT " + string.Join(",", Columns.Select(f => $"[{f}]")) +
                " FROM dbo.People WHERE ID=@id;" + (photo ?
                "SELECT TOP (2) FileId,Content FROM dbo.PhotoFiles WITH (UPDLOCK) WHERE PersonID=@id AND FileType=1;" : ""), id);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct)) throw new DBConcurrencyException();
            var values = Columns.ToDictionary(f => f, f => r[f.ToString()] switch
            {
                DBNull => null,
                DateTime date => DateOnly.FromDateTime(date),
                var v => v
            });
            int? fileId = null;
            string? digest = null;
            if (photo && await r.NextResultAsync(ct) && await r.ReadAsync(ct))
            {
                fileId = r.GetInt32(0);
                if (r[1] is byte[] bytes) digest = Convert.ToBase64String(SHA256.HashData(bytes));
                if (await r.ReadAsync(ct)) fileId = -1;
            }
            return new(values, fileId, digest);
        }

        public async Task<(CrewWriteOutcome, CrewVersion?, CrewWarning)> SaveAsync(EditPersonalDetails edit,
            Dictionary<F, object?> changes, CancellationToken ct)
        {
            var id = edit.Request.CrewId;
            var warnings = CrewWarning.None;
            foreach (var f in new[] { F.SRNnumber, F.SeaCrewNumber })
            {
                if (changes.GetValueOrDefault(f) is not string number) continue;
                using var duplicate = ForPerson($"SELECT TOP 1 1 FROM dbo.People WHERE ID<>@id AND [{f}]=@value", id);
                duplicate.Parameters.Add("@value", SqlDbType.NVarChar, 12).Value = number;
                if (await duplicate.ExecuteScalarAsync(ct) != null)
                    warnings |= f == F.SRNnumber ? CrewWarning.DuplicateSrn : CrewWarning.DuplicateSeaCrew;
            }
            if (edit.Operation == CrewOperation.Placement)
            {
                var placement = await PlacementAsync(id, changes, ct);
                if (placement != CrewWriteOutcome.Applied)
                    return (placement, null, placement == CrewWriteOutcome.Conflict ? CrewWarning.ServiceLink : CrewWarning.None);
            }
            using var cmd = ForPerson("", id);
            var setters = new List<string>();
            foreach (var (f, value) in changes)
            {
                if (f is F.Photo or F.ServicePlacement) continue;
                if (!Columns.Contains(f)) throw new InvalidOperationException();
                setters.Add($"[{f}]=@{f}");
                var type = f switch
                {
                    F.Bday or F.Availability => SqlDbType.Date,
                    F.RankID or F.FleetID or F.VesselID or F.PrincipalID or F.Age => SqlDbType.Int,
                    _ => SqlDbType.NVarChar
                };
                cmd.Parameters.Add("@" + f, type, type == SqlDbType.NVarChar ? -1 : 0).Value =
                    value is DateOnly date ? date.ToDateTime(TimeOnly.MinValue) : value ?? DBNull.Value;
            }
            // A photo-only change advances the parent version without replacing another field.
            if (edit.Picture != null) setters.Add("City=City");
            cmd.CommandText = "UPDATE dbo.People SET " + string.Join(",", setters) +
                " OUTPUT inserted.RowVersion WHERE ID=@id AND RowVersion=@expected";
            cmd.Parameters.Add("@expected", SqlDbType.Binary, 8).Value = Convert.FromBase64String(edit.Request.ExpectedVersion);
            if (await cmd.ExecuteScalarAsync(ct) is not byte[] version) return (CrewWriteOutcome.Conflict, null, warnings);
            if (edit.Operation == CrewOperation.Remark && !await RemarkAsync(edit, ct))
                return (CrewWriteOutcome.Invalid, null, warnings);
            if (edit.Picture is { } photo)
            {
                using var image = ForPerson(photo.OriginalId == null ?
                    "INSERT dbo.PhotoFiles(PersonID,FileType,FileName,ContentType,Content) VALUES(@id,1,@name,'image/png',@bytes)" :
                    "UPDATE dbo.PhotoFiles SET FileName=@name,ContentType='image/png',Content=@bytes WHERE PersonID=@id AND FileType=1 AND FileId=@file", id);
                image.Parameters.Add("@file", SqlDbType.Int).Value = (object?)photo.OriginalId ?? DBNull.Value;
                image.Parameters.Add("@name", SqlDbType.NVarChar, 255).Value = Guid.NewGuid().ToString("N") + ".png";
                image.Parameters.Add("@bytes", SqlDbType.VarBinary, -1).Value = photo.Bytes;
                if (await image.ExecuteNonQueryAsync(ct) != 1) return (CrewWriteOutcome.Conflict, null, warnings);
            }
            return (CrewWriteOutcome.Applied, CrewVersion.FromDatabase(version), warnings);
        }

        private async Task<bool> RemarkAsync(EditPersonalDetails edit, CancellationToken ct)
        {
            using var cmd = ForPerson("""
                IF @license IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.DocTypes WHERE DocTypeID=@license AND DocCategoryID=3 AND DocTypeName IS NOT NULL)
                    SELECT 0;
                ELSE BEGIN
                    INSERT dbo.CrewRemarks(CrewID,Remarks,ExtraRemarks,PrincipalAvior,[Date],DocTypeID,HigherLicense)
                    SELECT p.ID,p.Remarks,p.ExtraRemark,@kind,GETDATE(),@license,d.DocTypeName
                    FROM dbo.People p LEFT JOIN dbo.DocTypes d ON d.DocTypeID=@license WHERE p.ID=@id;
                    IF @kind IS NOT NULL
                        INSERT dbo.NREs(CrewID,CrewName,RankID,RankName,PrincipalID,PrincipalName,VesselID,VesselName,NREDate,NREReason,NREType)
                        SELECT p.ID,CONCAT(p.LastName,', ',p.FirstName,' ',p.MiddleName),p.RankID,r.RankCode,
                            p.PrincipalID,pr.PrincipalName,p.VesselID,v.VesselName,GETDATE(),p.ExtraRemark,@kind
                        FROM dbo.People p LEFT JOIN dbo.Ranks r ON r.RankID=p.RankID
                        LEFT JOIN dbo.Principals pr ON pr.PrincipalID=p.PrincipalID
                        LEFT JOIN dbo.Vessels v ON v.VesselID=p.VesselID WHERE p.ID=@id;
                    SELECT 1;
                END
                """, edit.Request.CrewId);
            cmd.Parameters.Add("@kind", SqlDbType.NVarChar, 50).Value = (object?)edit.NreType ?? DBNull.Value;
            cmd.Parameters.Add("@license", SqlDbType.Int).Value = (object?)edit.LicenseId ?? DBNull.Value;
            return await cmd.ExecuteScalarAsync(ct) is 1;
        }

        private async Task<CrewWriteOutcome> PlacementAsync(int id, Dictionary<F, object?> changes, CancellationToken ct)
        {
            using var cmd = ForPerson("""
                DECLARE @f int,@r int,@v int,@p int;
                SELECT @f=COALESCE(@fleet,FleetID),@r=COALESCE(@rank,RankID),
                    @v=CASE WHEN @setV=1 THEN @vessel ELSE VesselID END,
                    @p=CASE WHEN @setP=1 THEN @principal ELSE PrincipalID END FROM dbo.People WHERE ID=@id;
                IF (@fleet IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.Fleets WHERE FleetID=@f))
                    OR (@rank IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.Ranks WHERE RankID=@r))
                    OR (@p IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.Principals WHERE PrincipalID=@p))
                    OR (@v IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.Vessels WHERE VesselID=@v AND FleetID=@f
                        AND @p IN (PrincipalOfficerID,PrincipalRatingID,Principal_PrincipalID)))
                    BEGIN SELECT -1; RETURN; END;
                IF @rank IS NULL AND @fleet IS NULL BEGIN SELECT 0; RETURN; END;
                IF EXISTS(SELECT 1 FROM dbo.CrewContracts c LEFT JOIN dbo.CrewAssignments a
                    ON a.CrewAssignmentID=c.CrewAssignmentID AND a.CrewID=c.CrewID WHERE c.CrewID=@id AND a.CrewID IS NULL)
                    OR EXISTS(SELECT 1 FROM dbo.CrewAssignments a LEFT JOIN dbo.CrewContracts c
                    ON a.CrewAssignmentID=c.CrewAssignmentID WHERE a.CrewID=@id AND (c.CrewID IS NULL OR c.CrewID<>@id))
                    BEGIN SELECT -2; RETURN; END;
                DECLARE @a int;
                IF (SELECT COUNT(*) FROM dbo.CrewContracts WHERE CrewID=@id)=1
                    AND (SELECT COUNT(*) FROM dbo.CrewAssignments WHERE CrewID=@id)=1
                    SELECT @a=a.CrewAssignmentID FROM dbo.CrewContracts c JOIN dbo.CrewAssignments a
                    ON a.CrewAssignmentID=c.CrewAssignmentID AND a.CrewID=c.CrewID
                    WHERE c.CrewID=@id AND c.Status='NO CONTRACT' AND c.StartofContract IS NULL
                    AND c.EndofContract IS NULL AND c.DateSigned IS NULL AND a.SignOnDate IS NULL
                    AND a.SignOffDate IS NULL AND a.DepDate IS NULL AND a.ArvlDate IS NULL
                    AND (a.AviorStatus IS NULL OR a.AviorStatus IN ('NOT ASSIGNED','ON-VACATION'));
                IF @a IS NULL BEGIN
                    SELECT CASE WHEN @fleet IS NOT NULL AND EXISTS(
                        SELECT 1 FROM dbo.CrewContracts c JOIN dbo.People p ON p.ID=c.CrewID
                        WHERE c.CrewID=@id AND ISNULL(c.FleetID,-1)<>@fleet AND ISNULL(p.CrewStatus,'')<>'NEW CREW'
                        AND NOT EXISTS (SELECT 1 FROM dbo.CrewContracts newer WHERE newer.CrewID=@id
                            AND newer.CrewContractID<>c.CrewContractID)) THEN 2 ELSE 0 END;
                    RETURN;
                END;
                IF EXISTS(SELECT 1 FROM dbo.CrewContracts c JOIN dbo.CrewAssignments a ON a.CrewAssignmentID=c.CrewAssignmentID
                    JOIN dbo.People p ON p.ID=c.CrewID WHERE c.CrewID=@id AND
                    ((@rank IS NOT NULL AND (ISNULL(c.RankID,-1)<>ISNULL(p.RankID,-1) OR ISNULL(a.RankID,-1)<>ISNULL(p.RankID,-1)))
                    OR (@fleet IS NOT NULL AND (ISNULL(c.FleetID,-1)<>ISNULL(p.FleetID,-1) OR ISNULL(a.FleetID,-1)<>ISNULL(p.FleetID,-1)))))
                    BEGIN SELECT -2; RETURN; END;
                UPDATE dbo.CrewContracts SET RankID=COALESCE(@rank,RankID),FleetID=COALESCE(@fleet,FleetID)
                    WHERE CrewID=@id AND CrewAssignmentID=@a;
                IF @@ROWCOUNT<>1 THROW 50001,'Contract conflict',1;
                UPDATE dbo.CrewAssignments SET RankID=COALESCE(@rank,RankID),FleetID=COALESCE(@fleet,FleetID)
                    WHERE CrewID=@id AND CrewAssignmentID=@a;
                IF @@ROWCOUNT<>1 THROW 50002,'Assignment conflict',1;
                SELECT 1;
                """, id);
            foreach (var (name, f) in new[] { ("fleet", F.FleetID), ("rank", F.RankID), ("principal", F.PrincipalID), ("vessel", F.VesselID) })
                cmd.Parameters.Add("@" + name, SqlDbType.Int).Value = changes.GetValueOrDefault(f) ?? DBNull.Value;
            cmd.Parameters.Add("@setV", SqlDbType.Bit).Value = changes.ContainsKey(F.VesselID);
            cmd.Parameters.Add("@setP", SqlDbType.Bit).Value = changes.ContainsKey(F.PrincipalID);
            var result = (int)(await cmd.ExecuteScalarAsync(ct))!;
            if (result == 1) changes[F.ServicePlacement] = true;
            if (result == 2) changes[F.CrewStatus] = "NEW CREW";
            return result switch { -1 => CrewWriteOutcome.Invalid, -2 => CrewWriteOutcome.Conflict, _ => CrewWriteOutcome.Applied };
        }
    }
}
