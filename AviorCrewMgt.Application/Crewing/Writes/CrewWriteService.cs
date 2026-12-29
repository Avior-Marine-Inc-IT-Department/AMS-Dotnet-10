using AviorCrewMgt.Application.Authorization;


namespace AviorCrewMgt.Application.Crewing.Writes;

public sealed class CrewWriteService(ICrewWriteStore store, TimeProvider clock, ICrewWriteActivity activity)
{
    // actorId comes from the authenticated identity, never from the form.
    public async Task<CrewWriteResult> ChangeAddressAsync(string actorId, ChangeAddress command, CancellationToken ct)
    {
        var request = command.Request;
        CrewWriteResult result;
        try
        {
            result = await ExecuteAsync(actorId, command, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // SQL exceptions can contain rejected column values. Do not log their messages.

            result = new(CrewWriteOutcome.Failed);
        }
        activity.Record(
            CrewOperation.ChangeAddress, request.OperationId, actorId, request.CrewId, result.Outcome);
        return result;
    }

    private async Task<CrewWriteResult> ExecuteAsync(string actor, ChangeAddress command, CancellationToken ct)
    {
        var request = command.Request;
        if (string.IsNullOrWhiteSpace(actor) || actor.Length > 128 || request.CrewId <= 0 ||
            request.OperationId == Guid.Empty || CrewVersion.Parse(request.ExpectedVersion) is not { } expected ||
            string.IsNullOrWhiteSpace(command.Address) || string.IsNullOrWhiteSpace(command.City))
            return new(CrewWriteOutcome.Invalid);

        command = command with { Address = command.Address.Trim().ToUpperInvariant(), City = command.City.Trim().ToUpperInvariant() };
        if (command.Address.Length > 95 || command.City.Length > 95) return new(CrewWriteOutcome.Invalid);

        await using var tx = await store.BeginAsync(ct);
        var state = await tx.LockAsync(actor, request.CrewId, ct);
        if (state == null || state.Target.Id != request.CrewId ||
            !CrewProfileAccess.CanRead(state.Access.Scope, state.Target)) return new(CrewWriteOutcome.Unavailable);
        if (!state.Access.Allows(CrewOperation.ChangeAddress, state.Target)) return new(CrewWriteOutcome.Forbidden);

        var receipt = await tx.FindReceiptAsync(actor, command, ct);
        if (receipt != null)
            return receipt.SameRequest ? new(CrewWriteOutcome.Applied, receipt.Version, receipt.EventId)
                : new(CrewWriteOutcome.Conflict);
        if (expected != state.Version) return new(CrewWriteOutcome.Conflict);

        var fields = new List<CrewChangedField>();
        if (state.Address != command.Address) fields.Add(CrewChangedField.Address);
        if (state.City != command.City) fields.Add(CrewChangedField.City);
        bool deactivate = state.HasNre && !string.Equals(state.Target.EmploymentStatus, "INACTIVE", StringComparison.OrdinalIgnoreCase);
        if (deactivate)
        {
            if (!CrewChangeAccess.Allows(CrewChange.Deactivate, state.Access.Scope is CrewListScope.AllCrew,
                state.Access.IsOperations)) return new(CrewWriteOutcome.Forbidden);
            fields.Add(CrewChangedField.EmploymentStatus);
        }
        if (fields.Count == 0) return new(CrewWriteOutcome.Unchanged, expected);

        var version = await tx.UpdateAddressAsync(command, deactivate, ct);
        if (version == null || version == expected) return new(CrewWriteOutcome.Conflict);
        var entry = new CrewWriteEvent(Guid.NewGuid(), request.OperationId, actor, request.CrewId,
            CrewOperation.ChangeAddress, clock.GetUtcNow(), expected, version, fields.AsReadOnly());
        await tx.AppendAsync(entry, command, ct);
        await tx.CommitAsync(ct);
        return new(CrewWriteOutcome.Applied, version, entry.EventId);
    }
}
