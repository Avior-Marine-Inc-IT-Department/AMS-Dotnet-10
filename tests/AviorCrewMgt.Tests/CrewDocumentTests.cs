using AviorCrewMgt.Application.Authorization;
using AviorCrewMgt.Application.Crewing;

namespace AviorCrewMgt.Tests;

public class CrewDocumentTests
{
    [Fact]
    public async Task Query_can_read_all_crew_categories_and_inherited_duplicates()
    {
        var source = new Source();
        var data = Assert.IsType<CrewDocuments>(await source.Service().GetForUserAsync("user", 7, default));
        Assert.Equal(Enumerable.Range(1, 12).Append(15), data.Categories.Select(c => c.Id).Order());
        Assert.Equal([11, 12], data.Documents.Select(d => d.Id));
        Assert.Equal(2, data.Documents[0].Files.Count);
        Assert.True(await ReadFile(source.Service()));
    }

    [Fact]
    public async Task Invalid_requests_and_unapproved_accounts_do_not_reach_the_reader()
    {
        var source = new Source();
        var service = source.Service();
        Assert.Null(await service.GetForUserAsync(" ", 7, default));
        Assert.Null(await service.GetForUserAsync("user", 0, default));
        Assert.False(await ReadFile(service, 0, 21));
        Assert.False(await ReadFile(service, 11, -1));
        foreach (var role in new[] { "Admin", "Unknown" })
        {
            source.Role = role;
            await Denied(service);
        }
        source.Role = "Query";
        source.Principals = [];
        await Denied(service);
        Assert.Equal(0, source.Reads);
    }

    [Theory]
    [InlineData("Training")]
    [InlineData("Query")]
    [InlineData("Accounting")]
    public async Task Query_readers_share_profile_scope_for_documents_files_and_audits(string role)
    {
        var source = new Source { Role = role };
        var service = source.Service();
        Assert.NotNull(await service.GetForUserAsync("user", 7, default));
        Assert.True(await ReadFile(service));
        source.Principals = [30];
        Assert.NotNull(await service.GetForUserAsync("user", 7, default));
        Assert.Single((await service.GetAuditsForUserAsync("user", 7, default))!);
        Assert.True(await ReadFile(service));
        source.Principals = [31];
        await Denied(service);
    }

    [Fact]
    public async Task Fleet_and_principal_boundaries_are_rechecked_between_requests()
    {
        var source = new Source { Fleet = 2, Principals = [30] };
        var service = source.Service();
        Assert.NotNull(await service.GetForUserAsync("user", 7, default));
        source.Fleet = 3;
        await Denied(service);
        source.Fleet = 2;
        source.Principals = [31];
        await Denied(service);
        source.Role = "Admin";
        source.Principals = [30];
        source.Fleet = null;
        Assert.True(await ReadFile(service));
        source.Role = "Operations";
        source.Fleet = 2;
        source.Principals = null;
        Assert.True(await ReadFile(service));
        source.Fleet = null;
        await Denied(service);
    }

    [Fact]
    public async Task Inactive_requires_superadmin_and_target_id_must_always_match()
    {
        var source = new Source { Target = new(7, "INACTIVE", null, null) };
        var service = source.Service();
        await Denied(service);
        source.SuperAdmin = true;
        Assert.NotNull(await service.GetForUserAsync("user", 7, default));
        Assert.True(await ReadFile(service));
        source.Target = new(8, "ACTIVE", 2, 30);
        await Denied(service);
    }

    [Theory]
    [InlineData(8, 1)]
    [InlineData(7, 13)]
    [InlineData(7, 14)]
    [InlineData(7, 99)]
    public async Task Out_of_scope_document_or_file_is_rejected(int owner, int category)
    {
        await Denied(new Source { Owner = owner, Category = category }.Service());
    }

    [Fact]
    public async Task File_must_match_both_requested_ids_and_have_content()
    {
        var source = new Source();
        var service = source.Service();
        Assert.False(await ReadFile(service, 12, 21));
        Assert.False(await ReadFile(service, 11, 22));
        source.Length = 0;
        Assert.False(await ReadFile(service));
    }

    private static async Task Denied(CrewDocumentService service)
    {
        Assert.Null(await service.GetForUserAsync("user", 7, default));
        Assert.Null(await service.GetAuditsForUserAsync("user", 7, default));
        Assert.False(await ReadFile(service));
    }

    private static async Task<bool> ReadFile(CrewDocumentService service, int document = 11, int file = 21)
    {
        bool invoked = false;
        var allowed = await service.ReadFileForUserAsync("user", 7, document, file, (metadata, stream, _) =>
        {
            invoked = true;
            Assert.Equal(file, metadata.Id);
            Assert.Equal(42, stream.ReadByte());
            return Task.CompletedTask;
        }, default);
        Assert.Equal(allowed, invoked);
        return allowed;
    }

    // Ignore requested identifiers and scope so the service must check the returned record independently.
    private sealed class Source : ISuperAdminAccessReader, IOperationsFleetReader, ICrewAccessReader, ICrewDocumentReader
    {
        public CrewProfileTarget Target { get; set; } = new(7, "ACTIVE", 2, 30);
        public string Role { get; set; } = "Query";
        public bool SuperAdmin { get; set; }
        public int? Fleet { get; set; }
        public int[]? Principals { get; set; }
        public int Category { get; init; } = 1;
        public int Owner { get; init; } = 7;
        public int Length { get; set; } = 1;
        public int Reads { get; private set; }
        private CrewDocumentFile File => new(21, null, null, Length);

        public CrewDocumentService Service() => new(new CrewScopeResolver(this, this, this), this);
        public Task<bool> IsSuperAdminAsync(string id, CancellationToken ct) => Task.FromResult(SuperAdmin);
        public Task<OperationsFleetAssignment> FindAssignmentAsync(string id, CancellationToken ct) =>
            Task.FromResult<OperationsFleetAssignment>(Fleet is int fleet
                ? new OperationsFleetAssignment.Assigned(fleet) : new OperationsFleetAssignment.None());
        public Task<List<string>> GetAccessNamesAsync(string id, CancellationToken ct) =>
            Task.FromResult<List<string>>([Role]);
        public Task<int[]?> PrincipalSelectionAsync(string id, CancellationToken ct) => Task.FromResult(Principals);
        public Task<int[]?> InheritedPrincipalSelectionAsync(string id, CancellationToken ct) => Task.FromResult<int[]?>(null);

        public Task<ScopedCrewResult<CrewDocuments>?> ReadAsync(int crewId, CrewListScope scope, CancellationToken ct)
        {
            Reads++;
            var categories = CrewDocumentService.CategoryIds.Select(id => new CrewDocumentCategory(id, null)).ToArray();
            var doc = new CrewDocument(11, Owner, Category, 9, null, null, null, null, null, 0, 0,
                [File, File with { Id = 22 }]);
            return Task.FromResult<ScopedCrewResult<CrewDocuments>?>(new(Target,
                new(categories, [doc, doc with { Id = 12, Files = [] }])));
        }

        public Task<IReadOnlyList<ScopedCrewResult<CrewDocumentAudit>>> ReadAuditsAsync(
            int crewId, CrewListScope scope, CancellationToken ct)
        {
            Reads++;
            return Task.FromResult<IReadOnlyList<ScopedCrewResult<CrewDocumentAudit>>>(
                [new(Target, new(Owner, Category, "Test", DateTime.UnixEpoch))]);
        }

        public async Task<bool> ReadFileAsync(int crewId, int documentId, int fileId, CrewListScope scope,
            Func<ScopedCrewResult<CrewDocumentAttachment>, Stream, CancellationToken, Task<bool>> consume,
            CancellationToken ct)
        {
            Reads++;
            using var stream = new MemoryStream([42]);
            return await consume(new(Target, new(Owner, 11, Category, File)), stream, ct);
        }
    }
}
