using AviorCrewMgt.Application.Authorization;
using AviorCrewMgt.Application.Crewing;

namespace AviorCrewMgt.Tests;

public class CrewBeneficiaryTests
{
    private static readonly CrewBeneficiary Beneficiary = new(1, 7, null, null, null, new DateOnly(2000, 5, 3),
        null, null, null, null, true, false, new(null, null, null, null));
    private static readonly AllotmentInstruction Instruction = new(3, 7, 1, null, "Legacy", null, null,
        null, true, null, 200m, 100m, 50m, 0m, 0m);

    [Fact]
    public void Age_uses_calendar_birthday_and_ignores_invalid_dates()
    {
        Assert.Equal(25, Beneficiary.AgeOn(new(2026, 5, 2)));
        Assert.Equal(26, Beneficiary.AgeOn(new(2026, 5, 3)));
        Assert.Null(Beneficiary.AgeOn(new(1999, 5, 3)));
        Assert.Null((Beneficiary with { BirthDate = null }).AgeOn(new(2026, 5, 3)));
    }

    [Theory]
    [InlineData("Training")]
    [InlineData("Query")]
    [InlineData("Hydra")]
    public async Task Query_reads_all_rows_without_access_to_numbers(string role)
    {
        var source = new Source { Role = role, Target = new(7, "ACTIVE", 2, 1022) };
        var service = source.Service();
        var profile = Assert.IsType<BeneficiaryProfile>(await service.GetForUserAsync("user", 7, default));
        Assert.False(profile.CanRevealAccounts);
        Assert.Equal(4, profile.Records.Instructions.Count);
        Assert.True(Assert.Single(profile.Records.Beneficiaries).ForOwwa);
        Assert.DoesNotContain(source.Account.Number, System.Text.Json.JsonSerializer.Serialize(profile));
        Assert.Null(await service.RevealAccountForUserAsync("user", 7, 3, default));
        Assert.Equal(0, source.AccountReads);
    }

    [Fact]
    public async Task Operations_must_still_match_both_boundaries_on_reveal()
    {
        var source = new Source { Fleet = 2 };
        var service = source.Service();
        Assert.True((await service.GetForUserAsync("user", 7, default))!.CanRevealAccounts);
        Assert.Equal(source.Account.Number, await service.RevealAccountForUserAsync("user", 7, 3, default));
        source.Principals = [30];
        Assert.Equal(source.Account.Number, await service.RevealAccountForUserAsync("user", 7, 3, default));
        source.Principals = [31];
        Assert.Null(await service.GetForUserAsync("user", 7, default));
        Assert.Null(await service.RevealAccountForUserAsync("user", 7, 3, default));
        source.Principals = [30];
        source.Fleet = 4;
        Assert.Null(await service.RevealAccountForUserAsync("user", 7, 3, default));
        source.Fleet = null;
        Assert.False((await service.GetForUserAsync("user", 7, default))!.CanRevealAccounts);
        Assert.Null(await service.RevealAccountForUserAsync("user", 7, 3, default));
    }

    [Fact]
    public async Task Only_admin_can_read_inactive_and_empty_profiles_are_supported()
    {
        var source = new Source { Target = new(7, "INACTIVE", 2, 30), Fleet = 2, Data = new([], [], false) };
        var service = source.Service();
        Assert.Null(await service.GetForUserAsync("user", 7, default));
        Assert.Null(await service.RevealAccountForUserAsync("user", 7, 3, default));
        source.Admin = true;
        Assert.Empty((await service.GetForUserAsync("user", 7, default))!.Records.Instructions);
        Assert.Equal("00123456789012", await service.RevealAccountForUserAsync("user", 7, 3, default));
    }

    [Fact]
    public async Task Reject_inconsistent_owner_or_instruction_even_for_admin()
    {
        var source = new Source { Admin = true };
        var service = source.Service();
        Assert.Null(await service.GetForUserAsync("user", 8, default));
        Assert.Null(await service.RevealAccountForUserAsync("user", 8, 3, default));
        Assert.Null(await service.RevealAccountForUserAsync("user", 7, 4, default));
        source.Account = source.Account with { CrewId = 8 };
        Assert.Null(await service.RevealAccountForUserAsync("user", 7, 3, default));
        source.Data = new([Beneficiary with { CrewId = 8 }], [], false);
        Assert.Null(await service.GetForUserAsync("user", 7, default));
        source.Data = new([], [Instruction with { CrewId = 8 }], false);
        Assert.Null(await service.GetForUserAsync("user", 7, default));
    }

    private sealed class Source : ISuperAdminAccessReader, IOperationsFleetReader, ICrewAccessReader, ICrewBeneficiaryReader
    {
        public CrewProfileTarget Target { get; init; } = new(7, "ACTIVE", 2, 30);
        public CrewBeneficiaryRecords Data { get; set; } = new([Beneficiary],
            Enumerable.Range(3, 4).Select(id => Instruction with { Id = id }).ToArray(), false);
        public AllotmentAccount Account { get; set; } = new(7, 3, "00123456789012");
        public int AccountReads { get; private set; }
        public string Role { get; init; } = "Query";
        public bool Admin { get; set; }
        public int? Fleet { get; set; }
        public int[]? Principals { get; set; }
        public CrewBeneficiaryService Service() => new(new CrewScopeResolver(this, this, this), this);
        public Task<bool> IsSuperAdminAsync(string id, CancellationToken ct) => Task.FromResult(Admin);
        public Task<OperationsFleetAssignment> FindAssignmentAsync(string id, CancellationToken ct) =>
            Task.FromResult<OperationsFleetAssignment>(Fleet is int fleet
                ? new OperationsFleetAssignment.Assigned(fleet) : new OperationsFleetAssignment.None());
        public Task<List<string>> GetAccessNamesAsync(string id, CancellationToken ct) => Task.FromResult<List<string>>([Role]);
        public Task<int[]?> PrincipalSelectionAsync(string id, CancellationToken ct) => Task.FromResult(Principals);
        public Task<int[]?> InheritedPrincipalSelectionAsync(string id, CancellationToken ct) => Task.FromResult<int[]?>(null);
        public Task<ScopedCrewResult<CrewBeneficiaryRecords>?> ReadAsync(int id, CrewListScope scope, CancellationToken ct)
            => Task.FromResult<ScopedCrewResult<CrewBeneficiaryRecords>?>(new(Target, Data));
        public Task<ScopedCrewResult<AllotmentAccount>?> ReadAccountAsync(int id, int key, CrewListScope scope, CancellationToken ct)
        {
            AccountReads++;
            return Task.FromResult<ScopedCrewResult<AllotmentAccount>?>(new(Target, Account));
        }
    }
}
