using AviorCrewMgt.Application.Authorization;
using AviorCrewMgt.Application.Crewing;
using AviorCrewMgt.Application.Crewing.Writes;

namespace AviorCrewMgt.Tests;

public sealed class CrewWriteTests : ICrewWriteStore, ICrewWriteTransaction, ICrewWriteActivity
{
    private static readonly CrewVersion Original = CrewVersion.FromDatabase(new byte[8]);
    private static readonly CrewVersion Next = CrewVersion.FromDatabase([0, 0, 0, 0, 0, 0, 0, 1]);
    private readonly ChangeAddress command = new(new(Guid.NewGuid(), 7, Original.Token), " new ", "city");
    private CrewWriteState state = new(new(new CrewListScope.ActiveCrewInFleet(2), false),
        new(7, "ACTIVE", 2, 30), Original, "OLD", "CITY", false);
    private CrewWriteReceipt? receipt;
    private CrewWriteEvent? audit;
    private bool committed, updated, failAudit, stale;
    private CrewWriteOutcome? outcome;

    private Task<CrewWriteResult> Run(ChangeAddress? change = null) =>
        new CrewWriteService(this, TimeProvider.System, this).ChangeAddressAsync("actor", change ?? command, default);

    [Theory]
    [InlineData("")]
    [InlineData("AQ==")]
    [InlineData("AAAAAAAAAAA!")]
    public async Task Reject_malformed_version(string token)
    {
        Assert.Equal(CrewWriteOutcome.Invalid, (await Run(command with
        {
            Request = command.Request with { ExpectedVersion = token }
        })).Outcome);
        Assert.False(updated);
    }

    [Fact]
    public async Task Access_is_rechecked_before_conflict_or_receipt()
    {
        state = state with { Version = Next };
        receipt = new(Guid.NewGuid(), Next, true);
        foreach (CrewListScope scope in new CrewListScope[] {
            new CrewListScope.ActiveCrewAcrossFleets(), new CrewListScope.ActiveCrewInFleet(3),
            new CrewListScope.ForPrincipals(new([31], 2)), new CrewListScope.ForPrincipals(new([30], null)) })
        {
            state = state with { Access = new(scope, false) };
            Assert.Contains((await Run()).Outcome, new[] { CrewWriteOutcome.Forbidden, CrewWriteOutcome.Unavailable });
        }
        state = state with { Access = new(new CrewListScope.AllCrew(), false), Target = state.Target with { Id = 8 } };
        Assert.Equal(CrewWriteOutcome.Unavailable, (await Run()).Outcome);
        Assert.False(updated);
    }

    [Fact]
    public void Training_exception_uses_fleet_and_respects_principal_and_audit_boundaries()
    {
        var training = new CrewWriteAccess(new CrewListScope.ForPrincipals(new([1046], null)), true);
        var solvang = new CrewProfileTarget(7, "ACTIVE", 8, 1046);
        Assert.True(training.Allows(CrewOperation.ChangeAddress, solvang));
        Assert.False(training.CanViewPersonalAudit(solvang));
        Assert.False(training.Allows(CrewOperation.ChangeAddress, solvang with { FleetId = 3 }));
        Assert.False(training.Allows(CrewOperation.ChangeAddress, solvang with { EffectivePrincipalId = 8 }));
        Assert.False(training.Allows(CrewOperation.ChangeAddress, solvang with { EmploymentStatus = "INACTIVE" }));
        Assert.False(training.Allows((CrewOperation)999, solvang));
        Assert.True(state.Access.CanViewPersonalAudit(state.Target));
    }

    [Fact]
    public async Task No_op_and_conflicts_do_not_append()
    {
        Assert.Equal(CrewWriteOutcome.Unchanged, (await Run(command with { Address = "old" })).Outcome);
        Assert.False(updated);
        stale = true;
        Assert.Equal(CrewWriteOutcome.Conflict, (await Run()).Outcome);
        Assert.Null(audit);
        Assert.False(committed);
    }

    [Fact]
    public async Task Nre_is_evaluated_before_no_op_and_only_changed_field_names_are_audited()
    {
        state = state with { HasNre = true, Address = "NEW" };
        var result = await Run();
        Assert.Equal(CrewWriteOutcome.Applied, result.Outcome);
        Assert.Equal(result.EventId, audit!.EventId);
        Assert.Equal(CrewChangedField.EmploymentStatus, Assert.Single(audit.Fields));
        Assert.Equal(Original, audit.Before);
        Assert.Equal(Next, audit.After);
        Assert.True(committed);
    }

    [Fact]
    public async Task Audit_failure_never_commits()
    {
        failAudit = true;
        Assert.Equal(CrewWriteOutcome.Failed, (await Run()).Outcome);
        Assert.True(updated);
        Assert.False(committed);
        Assert.Equal(CrewWriteOutcome.Failed, outcome);
    }

    [Fact]
    public async Task Retry_requires_same_request()
    {
        state = state with { Version = Next };
        Assert.Equal(CrewWriteOutcome.Conflict, (await Run()).Outcome);
        receipt = new(Guid.NewGuid(), Next, true);
        Assert.Equal(receipt.EventId, (await Run()).EventId);
        receipt = receipt with { SameRequest = false };
        Assert.Equal(CrewWriteOutcome.Conflict, (await Run()).Outcome);
        Assert.False(updated);
    }

    public Task<ICrewWriteTransaction> BeginAsync(CancellationToken ct) => Task.FromResult<ICrewWriteTransaction>(this);
    public Task<CrewWriteState?> LockAsync(string actorId, int crewId, CancellationToken ct) => Task.FromResult<CrewWriteState?>(state);
    public Task<CrewWriteReceipt?> FindReceiptAsync(string actorId, ICrewCommand input, CancellationToken ct) => Task.FromResult(receipt);
    public Task<CrewVersion?> UpdateAddressAsync(ChangeAddress input, bool deactivate, CancellationToken ct)
    {
        updated = true;
        return Task.FromResult<CrewVersion?>(stale ? null : Next);
    }
    Task ICrewWriteTransaction.AppendAsync(CrewWriteEvent entry, ICrewCommand input, CancellationToken ct)
    {
        if (failAudit) throw new InvalidOperationException();
        audit = entry;
        return Task.CompletedTask;
    }
    Task ICrewWriteTransaction.CommitAsync(CancellationToken ct)
    {
        committed = true;
        return Task.CompletedTask;
    }
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    void ICrewWriteActivity.Record(CrewOperation operation, Guid operationId, string actorId, int crewId, CrewWriteOutcome result)
        => outcome = result;
}
