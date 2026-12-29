using AviorCrewMgt.Application.Authorization;
using F = AviorCrewMgt.Application.Crewing.Writes.CrewChangedField;

namespace AviorCrewMgt.Application.Crewing.Writes;

public sealed class PersonalDetailsService(IPersonalStore store, TimeProvider clock, ICrewWriteActivity activity, IPhotoDecoder decoder)
{
    private static bool Valid(string actor, int id) => !string.IsNullOrWhiteSpace(actor) && actor.Length <= 128 && id > 0;

    public async Task<IReadOnlyList<int>> BrokenLinksAsync(string actor, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(actor) || actor.Length > 128) return [];
        await using var tx = await store.BeginReadAsync(ct);
        return await tx.BrokenLinksAsync(actor, ct);
    }

    public async Task<(bool Reveal, bool Edit)> CapabilitiesAsync(string actor, int id, bool desktop, CancellationToken ct)
    {
        if (!Valid(actor, id)) return default;
        await using var tx = await store.BeginReadAsync(ct);
        var state = await tx.LockAsync(actor, id, ct);
        if (state == null || state.Target.Id != id) return default;
        return (state.Access.CanRevealGovernment(state.Target),
            desktop && state.Access.Allows(CrewOperation.ChangeAddress, state.Target) && await tx.ReadyAsync(ct));
    }

    public async Task<IReadOnlyList<ProfileChoice>?> ChoicesAsync(string actor, int id, F field, CancellationToken ct)
    {
        if (!Valid(actor, id) || field is not (F.Remarks or F.RankID or F.FleetID or F.PrincipalID or F.VesselID)) return null;
        await using var tx = await store.BeginReadAsync(ct);
        var state = await tx.LockAsync(actor, id, ct);
        if (state == null || state.Target.Id != id || !state.Access.Allows(CrewOperation.ChangeAddress, state.Target)) return null;
        var data = await tx.ReadAsync(id, false, ct);
        return PersonalRules.Allowed(state, data.Values[F.AviorStatus] as string, field)
            ? await tx.ChoicesAsync(field, ct) : null;
    }

    public async Task<EditProjection?> OpenAsync(string actor, int id, CancellationToken ct)
    {
        if (!Valid(actor, id)) return null;
        await using var tx = await store.BeginReadAsync(ct);
        var state = await tx.LockAsync(actor, id, ct);
        if (state == null || state.Target.Id != id || !state.Access.Allows(CrewOperation.ChangeAddress, state.Target)) return null;
        var data = await tx.ReadAsync(id, PersonalRules.Allowed(state, null, F.Photo), ct);
        var allowed = Enum.GetValues<F>().Where(f => PersonalRules.Allowed(state, data.Values[F.AviorStatus] as string, f)).ToHashSet();
        return new(state.Version, data.Values.Where(x => allowed.Contains(x.Key) && !PersonalRules.Government(x.Key))
            .ToDictionary(), allowed, data.PictureId, data.Digest);
    }

    public async Task<string?> RevealAsync(string actor, int id, F field, CancellationToken ct)
    {
        if (!Valid(actor, id) || !PersonalRules.Government(field)) return null;
        await using var tx = await store.BeginReadAsync(ct);
        var state = await tx.LockAsync(actor, id, ct);
        if (state == null || state.Target.Id != id || !state.Access.CanRevealGovernment(state.Target)) return null;
        return (await tx.ReadAsync(id, false, ct)).Values[field] as string;
    }

    public async Task<CrewWriteResult> SaveAsync(string actor, EditPersonalDetails edit, CancellationToken ct)
    {
        CrewWriteResult result;
        try { result = await ExecuteAsync(actor, edit, ct); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception) { result = new(CrewWriteOutcome.Failed); }
        activity.Record(edit.Operation, edit.Request.OperationId, actor, edit.Request.CrewId, result.Outcome);
        return result;
    }

    private async Task<CrewWriteResult> ExecuteAsync(string actor, EditPersonalDetails edit, CancellationToken ct)
    {
        var req = edit.Request;
        var op = edit.Operation;
        bool photo = op == CrewOperation.Photo;
        var invalid = new CrewWriteResult(CrewWriteOutcome.Invalid);
        if (!Valid(actor, req.CrewId) || req.OperationId == Guid.Empty || CrewVersion.Parse(req.ExpectedVersion) is not { } version
            || edit.Changes == null || photo != (edit.Picture != null) || photo != (edit.Changes.Count == 0)
            || edit.Changes.Keys.Any(f => PersonalRules.Group(f) != op || f == F.Photo)
            || op != CrewOperation.Remark && (edit.LicenseId != null || edit.NreType != null)) return invalid;
        edit = edit with { Changes = edit.Changes.OrderBy(p => p.Key).ToDictionary() };
        if (edit.Picture is { } file)
        {
            if (file.Bytes is not { Length: > 0 and <= 5242880 } || decoder.Clean(file.Bytes) is not { } clean) return invalid;
            edit = edit with { Picture = file with { Bytes = clean } };
        }

        await using var tx = await store.BeginPersonalAsync(ct);
        var state = await tx.LockAsync(actor, req.CrewId, ct);
        if (state == null || state.Target.Id != req.CrewId || !CrewProfileAccess.CanRead(state.Access.Scope, state.Target))
            return new(CrewWriteOutcome.Unavailable);
        if (!state.Access.Allows(CrewOperation.ChangeAddress, state.Target)) return new(CrewWriteOutcome.Forbidden);
        var data = await tx.ReadAsync(req.CrewId, photo, ct);
        var old = data.Values;
        bool Allowed(F f) => PersonalRules.Allowed(state, old[F.AviorStatus] as string, f);
        if (photo && !Allowed(F.Photo) || edit.Changes.Keys.Any(f => !Allowed(f))) return new(CrewWriteOutcome.Forbidden);
        var receipt = await tx.FindReceiptAsync(actor, edit, ct);
        if (receipt != null) return receipt.SameRequest ? new(CrewWriteOutcome.Applied, receipt.Version, receipt.EventId)
            : new(CrewWriteOutcome.Conflict);
        if (state.Version != version) return new(CrewWriteOutcome.Conflict);
        bool admin = state.Access.Scope is CrewListScope.AllCrew;
        var changes = new Dictionary<F, object?>();
        var today = DateOnly.FromDateTime(clock.GetLocalNow().Date);
        foreach (var (key, input) in edit.Changes)
        {
            if (!PersonalRules.Parse(key, input, admin, today, out var value)) return invalid;
            if (!Equals(value, old[key])) changes[key] = value;
        }
        if (!admin && (edit.Changes.ContainsKey(F.EmailAddress) || edit.Changes.ContainsKey(F.ContactNumber))
            && (string.IsNullOrWhiteSpace(changes.GetValueOrDefault(F.EmailAddress, old[F.EmailAddress]) as string)
            || string.IsNullOrWhiteSpace(changes.GetValueOrDefault(F.ContactNumber, old[F.ContactNumber]) as string))) return invalid;
        if (edit.Picture is { } image)
        {
            if (data.PictureId == -1 || image.OriginalId != data.PictureId || image.OriginalDigest != data.Digest)
                return new(CrewWriteOutcome.Conflict);
            changes[F.Photo] = image.Bytes;
        }
        if (changes.GetValueOrDefault(F.Bday) is DateOnly birth)
        {
            int years = today.Year - birth.Year;
            changes[F.Age] = years - (birth.AddYears(years) > today ? 1 : 0);
        }
        if (op == CrewOperation.Remark)
        {
            if (!edit.Changes.ContainsKey(F.Remarks) || !edit.Changes.ContainsKey(F.ExtraRemark)) return invalid;
            var remark = changes.GetValueOrDefault(F.Remarks, old[F.Remarks]) as string;
            var description = changes.GetValueOrDefault(F.ExtraRemark, old[F.ExtraRemark]);
            if ((remark == null) != (description == null) || remark == null && !admin
                || (remark == "NRE" ? edit.NreType is not ("FOR PRINCIPAL ONLY" or "FOR AVIOR") : edit.NreType != null)
                || (remark == "WITH HIGHER LICENSE" ? edit.LicenseId is not > 0 : edit.LicenseId != null)) return invalid;
        }
        else
        {
            if (Equals(changes.GetValueOrDefault(F.EmploymentStatus), "ACTIVE") && (!admin || state.HasNre))
                return new(CrewWriteOutcome.Forbidden);
            if (state.HasNre && !string.Equals(state.Target.EmploymentStatus, "INACTIVE", StringComparison.OrdinalIgnoreCase))
            {
                if (!admin && !state.Access.IsOperations) return new(CrewWriteOutcome.Forbidden);
                changes[F.EmploymentStatus] = "INACTIVE";
            }
        }
        if (changes.Count == 0) return new(CrewWriteOutcome.Unchanged, version);
        var saved = await tx.SaveAsync(edit, changes, ct);
        if (saved.Outcome != CrewWriteOutcome.Applied) return new(saved.Outcome, Warnings: saved.Warnings);
        if (saved.Version == null || saved.Version == version) return new(CrewWriteOutcome.Conflict);
        var audit = new CrewWriteEvent(Guid.NewGuid(), req.OperationId, actor, req.CrewId, op, clock.GetUtcNow(),
            version, saved.Version, changes.Keys.ToArray());
        await tx.AppendAsync(audit, edit, ct);
        await tx.CommitAsync(ct);
        return new(CrewWriteOutcome.Applied, saved.Version, audit.EventId, saved.Warnings);
    }
}
