using AviorCrewMgt.Application.Authorization;

namespace AviorCrewMgt.Tests;

public sealed class CrewScopeResolverTests
{
    [Fact]
    public async Task Empty_user_restriction_denies_even_with_group_and_legacy_access()
    {
        var source = new AccessSource([], [1042]);
        Assert.Null(await source.Resolve());
        Assert.False(source.ReadGroup);
    }

    [Fact]
    public async Task Removing_user_override_inherits_group_before_legacy_role()
    {
        var source = new AccessSource(null, [1042]);
        var scope = Assert.IsType<CrewListScope.ForPrincipals>(await source.Resolve());
        Assert.Equal(new[] { 1042 }, scope.Selection.PrincipalIds);
    }

    [Fact]
    public async Task Empty_group_restriction_denies_legacy_access()
    {
        Assert.Null(await new AccessSource(null, []).Resolve());
    }

    [Fact]
    public async Task Missing_user_and_group_restrictions_use_legacy_role()
    {
        var scope = Assert.IsType<CrewListScope.ForPrincipals>(await new AccessSource(null, null).Resolve());
        Assert.Equal(new[] { 1031, 1039 }, scope.Selection.PrincipalIds);
    }

    private sealed class AccessSource(int[]? individual, int[]? group)
        : ISuperAdminAccessReader, IOperationsFleetReader, ICrewAccessReader
    {
        public bool ReadGroup { get; private set; }

        public Task<CrewListScope?> Resolve() =>
            new CrewScopeResolver(this, this, this).ResolveAsync("operator", CancellationToken.None);

        public Task<bool> IsSuperAdminAsync(string userId, CancellationToken ct) => Task.FromResult(false);

        public Task<OperationsFleetAssignment> FindAssignmentAsync(string userId, CancellationToken ct) =>
            Task.FromResult<OperationsFleetAssignment>(new OperationsFleetAssignment.None());

        public Task<List<string>> GetAccessNamesAsync(string userId, CancellationToken ct) =>
            Task.FromResult<List<string>>(["Noatun"]);

        public Task<int[]?> PrincipalSelectionAsync(string id, CancellationToken ct) => Task.FromResult(individual);

        public Task<int[]?> InheritedPrincipalSelectionAsync(string userId, CancellationToken ct)
        {
            ReadGroup = true;
            return Task.FromResult(group);
        }
    }
}
