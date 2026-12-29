using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using AviorCrewMgt.Application.Authorization;
using AviorCrewMgt.Application.Crewing;
using AviorCrewMgt.Application.Crewing.Writes;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace AviorCrewMgt.Infrastructure.Crewing;

internal sealed class CrewWriteActivity(ILogger<CrewWriteActivity> logger) : ICrewWriteActivity
{
    public void Record(CrewOperation operation, Guid operationId, string actorId, int crewId, CrewWriteOutcome outcome) =>
        logger.LogInformation("Crew write {Operation} {OperationId} by {ActorId} for {CrewId}: {Outcome}",
            operation, operationId, actorId, crewId, outcome);
}

internal sealed partial class CrewWriteStore(IConfiguration configuration) : ICrewWriteStore, IPersonalStore
{
    public async Task<ICrewWriteTransaction> BeginAsync(CancellationToken ct) => await BeginPersonalAsync(ct);

    public async Task<IPersonalTransaction> BeginPersonalAsync(CancellationToken ct)
    {
        var key = Convert.FromBase64String(configuration["CrewWrites:ReceiptKey"]
            ?? throw new InvalidOperationException("Missing crew write receipt key."));
        if (key.Length != 32) throw new InvalidOperationException("Expected a 32-byte receipt key.");
        return await ConnectAsync(key, ct);
    }

    public Task<IPersonalTransaction> BeginReadAsync(CancellationToken ct) => ConnectAsync([], ct);

    private async Task<IPersonalTransaction> ConnectAsync(byte[] key, CancellationToken ct)
    {
        var db = new SqlConnection(configuration.GetConnectionString("DefaultConnection"));
        try
        {
            await db.OpenAsync(ct);
            var tx = (SqlTransaction)await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            return new Transaction(db, tx, key);
        }
        catch
        {
            await db.DisposeAsync();
            throw;
        }
    }

    private sealed partial class Transaction(SqlConnection db, SqlTransaction tx, byte[] key) : IPersonalTransaction
    {
        private SqlCommand Command(string sql) => new(sql, db, tx);

        // All access reads use the same serializable transaction as the UPDATE.
        private async Task<CrewWriteAccess> AccessAsync(string actor, CancellationToken ct)
        {
            using var cmd = Command("""
                SELECT g.Name, f.FleetID FROM dbo.ApplicationUserGroups m
                JOIN dbo.Groups g ON m.GroupId=g.Id
                LEFT JOIN dbo.Fleets f ON UPPER(g.Name)=UPPER(f.FleetCode)
                WHERE m.UserId=@actor;
                SELECT r.Name FROM dbo.AspNetUserRoles m JOIN dbo.AspNetRoles r ON r.Id=m.RoleId WHERE m.UserId=@actor
                UNION SELECT r.Name FROM dbo.ApplicationUserGroups m JOIN dbo.ApplicationRoleGroups a ON a.GroupId=m.GroupId
                    JOIN dbo.AspNetRoles r ON r.Id=a.RoleId WHERE m.UserId=@actor;
                SELECT ClaimValue FROM dbo.AspNetUserClaims
                WHERE User_Id=@actor AND ClaimType=N'AviorCrewMgt.PrincipalBoundary';
                SELECT s.PrincipalIds FROM dbo.AviorCrewGroupPrincipalScope s
                JOIN dbo.ApplicationUserGroups m ON m.GroupId=s.GroupId WHERE m.UserId=@actor;
                """);
            cmd.Parameters.Add("@actor", SqlDbType.NVarChar, 128).Value = actor;
            await using var r = await cmd.ExecuteReaderAsync(ct);
            var fleets = new List<int?>();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool admin = false;
            while (await r.ReadAsync(ct))
            {
                var group = r.GetString(0).ToUpperInvariant();
                if (group == "SUPERADMINS") admin = true;
                if (group is "FLEETA" or "FLEETB" or "FLEETC" or "FLEETD" or "FLEETE" or "FLEETF" or "FLEETG")
                    fleets.Add(r[1] as int?);
                if (group is "NOATUN" or "HYDRA" or "BOOMSMA" or "YOKOHAMA") names.Add(group);
            }
            if (admin) return new(new CrewListScope.AllCrew(), false);
            await r.NextResultAsync(ct);
            while (await r.ReadAsync(ct))
                if (r[0] is string name) names.Add(name);
            await r.NextResultAsync(ct);
            HashSet<int>? ids = null;
            while (await r.ReadAsync(ct))
            {
                ids ??= [];
                if (int.TryParse(r[0] as string, out var id)) ids.Add(id);
            }
            await r.NextResultAsync(ct);
            if (ids == null)
            {
                while (await r.ReadAsync(ct))
                {
                    ids ??= [];
                    ids.UnionWith(JsonSerializer.Deserialize<int[]>(r.GetString(0)) ?? []);
                }
            }
            var scope = DirectoryCrewPolicy.Resolve(OperationsFleetAssignment.FromMemberships(fleets),
                names.ToArray(), ids?.ToArray());
            return new(scope, names.Contains("Training"), names.Contains("Query"));
        }

        public async Task<CrewWriteState?> LockAsync(string actorId, int crewId, CancellationToken ct)
        {
            var access = await AccessAsync(actorId, ct);
            if (access.Scope == null) return null;
            using var cmd = Command($"""
                SELECT p.ID,p.EmploymentStatus,p.FleetID,accessScope.EffectivePrincipalID,
                    p.RowVersion,p.Address,p.City,p.Remarks
                FROM dbo.People p WITH (UPDLOCK)
                {CrewScopeSql.EffectivePrincipal}
                WHERE p.ID=@id
                """);
            cmd.Parameters.Add("@id", SqlDbType.Int).Value = crewId;
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct)) return null;
            var target = new CrewProfileTarget(r.GetInt32(0), r[1] as string, r[2] as int?, r[3] as int?);
            if (!CrewProfileAccess.CanRead(access.Scope, target)) return null;
            return new(access, target, CrewVersion.FromDatabase((byte[])r[4]), r[5] as string, r[6] as string,
                string.Equals((r[7] as string)?.Trim(), "NRE", StringComparison.OrdinalIgnoreCase));
        }

        private byte[] Fingerprint(string actor, ICrewCommand command) =>
            HMACSHA256.HashData(key.Length == 32 ? key : throw new InvalidOperationException(), JsonSerializer.SerializeToUtf8Bytes(new { actor, operation = command.GetType().Name, command = (object)command }));

        public async Task<CrewWriteReceipt?> FindReceiptAsync(string actorId, ICrewCommand command, CancellationToken ct)
        {
            using var cmd = Command("""
                SELECT EventId,AfterVersion,RequestFingerprint FROM dbo.AviorCrewWriteAudit WITH (UPDLOCK)
                WHERE OperationId=@operationId
                """);
            cmd.Parameters.Add("@operationId", SqlDbType.UniqueIdentifier).Value = command.Request.OperationId;
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct)) return null;
            return new(r.GetGuid(0), CrewVersion.FromDatabase((byte[])r[1]),
                CryptographicOperations.FixedTimeEquals((byte[])r[2], Fingerprint(actorId, command)));
        }

        public async Task<CrewVersion?> UpdateAddressAsync(ChangeAddress command, bool deactivate, CancellationToken ct)
        {
            using var cmd = Command($"""
                UPDATE dbo.People SET Address=@address, City=@city
                {(deactivate ? ", EmploymentStatus=N'INACTIVE'" : "")}
                OUTPUT inserted.RowVersion WHERE ID=@id AND RowVersion=@expected
                """);
            cmd.Parameters.Add("@address", SqlDbType.NVarChar, 95).Value = command.Address;
            cmd.Parameters.Add("@city", SqlDbType.NVarChar, 95).Value = command.City;
            cmd.Parameters.Add("@id", SqlDbType.Int).Value = command.Request.CrewId;
            cmd.Parameters.Add("@expected", SqlDbType.Binary, 8).Value = Convert.FromBase64String(command.Request.ExpectedVersion);
            return await cmd.ExecuteScalarAsync(ct) is byte[] bytes ? CrewVersion.FromDatabase(bytes) : null;
        }

        public async Task AppendAsync(CrewWriteEvent entry, ICrewCommand command, CancellationToken ct)
        {
            using var cmd = Command("""
                INSERT dbo.AviorCrewWriteAudit
                    (EventId,OperationId,ActorId,CrewId,Operation,OccurredUtc,BeforeVersion,AfterVersion,ChangedFields,RequestFingerprint)
                VALUES (@event,@id,@actor,@crew,@action,@utc,@before,@after,@fields,@fingerprint)
                """);
            cmd.Parameters.Add("@event", SqlDbType.UniqueIdentifier).Value = entry.EventId;
            cmd.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = entry.OperationId;
            cmd.Parameters.Add("@actor", SqlDbType.NVarChar, 128).Value = entry.ActorId;
            cmd.Parameters.Add("@crew", SqlDbType.Int).Value = entry.CrewId;
            cmd.Parameters.Add("@action", SqlDbType.NVarChar, 64).Value = entry.Operation.ToString();
            cmd.Parameters.Add("@utc", SqlDbType.DateTime2).Value = entry.OccurredUtc.UtcDateTime;
            cmd.Parameters.Add("@before", SqlDbType.Binary, 8).Value = Convert.FromBase64String(entry.Before.Token);
            cmd.Parameters.Add("@after", SqlDbType.Binary, 8).Value = Convert.FromBase64String(entry.After.Token);
            cmd.Parameters.Add("@fields", SqlDbType.NVarChar, 512).Value = string.Join(",", entry.Fields);
            cmd.Parameters.Add("@fingerprint", SqlDbType.Binary, 32).Value = Fingerprint(entry.ActorId, command);
            if (await cmd.ExecuteNonQueryAsync(ct) != 1) throw new InvalidOperationException("Audit insert failed.");
        }

        public Task CommitAsync(CancellationToken ct) => tx.CommitAsync(ct);

        public async ValueTask DisposeAsync()
        {
            CryptographicOperations.ZeroMemory(key);
            try { await tx.DisposeAsync(); }
            finally { await db.DisposeAsync(); }
        }
    }
}
