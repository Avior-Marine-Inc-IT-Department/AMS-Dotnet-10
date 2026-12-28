using AviorCrewMgt.Application.Authorization;
using AviorCrewMgt.Application.Crewing;

namespace AviorCrewMgt.Tests;

public class CrewContractTests
{
    [Theory]
    [InlineData("Training")]
    [InlineData("Query")]
    public async Task Readers_see_prior_records_but_only_matching_period_files(string role)
    {
        var source = new Source { Role = role };
        var service = source.Service();
        var result = Assert.IsType<CrewContractRecords>(await service.GetForUserAsync("user", 7, default));
        Assert.Single(result.Contracts[0].Files);
        Assert.True(await ReadFile(service));

        source.Contract = source.Contract with { Status = "NO CONTRACT", AssignmentId = null };
        var placeholder = Assert.Single((await service.GetForUserAsync("user", 7, default))!.Contracts);
        Assert.True(placeholder.IsPlaceholder);
        Assert.Empty(placeholder.Files);
        Assert.False(await ReadFile(service));
    }

    [Theory]
    [InlineData(3, 30, 2, 30)]
    [InlineData(2, 31, 2, 30)]
    [InlineData(2, 30, 2, 31)]
    [InlineData(2, 30, 3, 30)]
    [InlineData(2, null, 2, null)]
    [InlineData(null, 30, null, 30)]
    [InlineData(2, 31, 2, 31)]
    public async Task Conflicting_or_unknown_period_hides_files_even_for_global_reader(
        int? fleet, int? principal, int? assignmentFleet, int? assignmentPrincipal)
    {
        var source = new Source { SuperAdmin = true };
        source.Contract = source.Contract with { Placement = Placement(fleet, principal) };
        source.Assignment = source.Assignment with { Placement = Placement(assignmentFleet, assignmentPrincipal) };
        var service = source.Service();
        var data = await service.GetForUserAsync("user", 7, default);
        Assert.Empty(Assert.Single(data!.Contracts).Files);
        Assert.Single(data.Assignments);
        Assert.False(await ReadFile(service));
    }

    [Fact]
    public async Task File_requires_matching_contract_assignment_owner_and_file()
    {
        var source = new Source();
        var service = source.Service();
        Assert.False(await ReadFile(service, 12, 21));
        Assert.False(await ReadFile(service, 11, 22));
        source.Contract = source.Contract with { AssignmentId = 99 };
        Assert.Empty((await service.GetForUserAsync("user", 7, default))!.Contracts[0].Files);
        Assert.False(await ReadFile(service));
        source.Assignment = source.Assignment with { Id = 99, CrewId = 8 };
        Assert.Null(await service.GetForUserAsync("user", 7, default));
        Assert.False(await ReadFile(service));
    }

    [Fact]
    public async Task Scope_is_resolved_again_after_role_fleet_or_principal_changes()
    {
        var source = new Source { Fleet = 2, Principals = [30] };
        var service = source.Service();
        Assert.NotNull(await service.GetForUserAsync("user", 7, default));
        source.Fleet = 3;
        Assert.False(await ReadFile(service));
        source.Fleet = 2;
        source.Principals = [31];
        Assert.Null(await service.GetForUserAsync("user", 7, default));
        Assert.False(await ReadFile(service));
        source.Principals = [];
        Assert.False(await ReadFile(service));
        source.SuperAdmin = true;
        source.Target = source.Target with { EmploymentStatus = "INACTIVE" };
        Assert.True(await ReadFile(service));
        source.SuperAdmin = false;
        source.Principals = null;
        Assert.False(await ReadFile(service));
        Assert.Null(await service.GetForUserAsync("", 7, default));
    }

    private static async Task<bool> ReadFile(CrewContractService service, int contract = 11, int file = 21)
    {
        bool invoked = false;
        var allowed = await service.ReadFileForUserAsync("user", 7, contract, file, (metadata, stream, _) =>
        {
            invoked = true;
            Assert.Equal(file, metadata.Id);
            Assert.Equal(42, stream.ReadByte());
            return Task.CompletedTask;
        }, default);
        Assert.Equal(allowed, invoked);
        return allowed;
    }

    private static ContractPlacement Placement(int? fleet, int? principal) =>
        new(fleet, null, principal, null, null, null, null, null);

    // Return data even on a mismatch to test the service independently of the SQL filters.
    private sealed class Source : ISuperAdminAccessReader, IOperationsFleetReader, ICrewAccessReader, ICrewContractReader
    {
        private static readonly CrewDocumentFile File = new(21, null, "application/pdf", 1);
        public CrewProfileTarget Target { get; set; } = new(7, "ACTIVE", 2, 30);
        public CrewAssignment Assignment { get; set; } = new(10, 7, Placement(2, 30), "ON-VACATION",
            null, null, true, null, null, true, 0, 60, 0, true);
        public CrewContract Contract { get; set; } = new(11, 7, 10, Placement(2, 30),
            0, "FINISHED CONTRACT", null, null, null, null, 2, [File]);
        public string Role { get; init; } = "Query";
        public bool SuperAdmin { get; set; }
        public int? Fleet { get; set; }
        public int[]? Principals { get; set; }

        public CrewContractService Service() => new(new CrewScopeResolver(this, this, this), this);
        public Task<bool> IsSuperAdminAsync(string id, CancellationToken ct) => Task.FromResult(SuperAdmin);
        public Task<OperationsFleetAssignment> FindAssignmentAsync(string id, CancellationToken ct) =>
            Task.FromResult<OperationsFleetAssignment>(Fleet is int fleet
                ? new OperationsFleetAssignment.Assigned(fleet) : new OperationsFleetAssignment.None());
        public Task<List<string>> GetAccessNamesAsync(string id, CancellationToken ct) =>
            Task.FromResult<List<string>>([Role]);
        public Task<int[]?> PrincipalSelectionAsync(string id, CancellationToken ct) => Task.FromResult(Principals);
        public Task<int[]?> InheritedPrincipalSelectionAsync(string id, CancellationToken ct) => Task.FromResult<int[]?>(null);

        public Task<ScopedCrewResult<CrewContractRecords>?> ReadAsync(int crewId, CrewListScope scope, CancellationToken ct) =>
            Task.FromResult<ScopedCrewResult<CrewContractRecords>?>(new(Target, new([Assignment], [Contract])));

        public async Task<bool> ReadFileAsync(int crewId, int contractId, int fileId, CrewListScope scope,
            Func<ScopedCrewResult<ContractAttachment>, Stream, CancellationToken, Task<bool>> consume, CancellationToken ct)
        {
            using var stream = new MemoryStream([42]);
            return await consume(new(Target, new(Contract, Assignment, File)), stream, ct);
        }
    }
}
