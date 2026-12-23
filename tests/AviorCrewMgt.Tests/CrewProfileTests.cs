using AviorCrewMgt.Application.Authorization;
using AviorCrewMgt.Application.Crewing;

namespace AviorCrewMgt.Tests;

public class CrewProfileTests
{
    private static readonly CrewProfile Profile = new()
    {
        Id = 7,
        LastName = "Test",
        FirstName = "Alex",
        MiddleName = "",
        BirthDate = new DateOnly(2000, 3, 1),
        GovernmentNumbers = new("123", null, null, null)
    };

    [Fact]
    public void Age_uses_completed_birthdays()
    {
        var today = new DateOnly(2026, 2, 28);
        Assert.Equal(25, Profile.AgeOn(today));
        Assert.Equal(26, Profile.AgeOn(today.AddDays(1)));
        Assert.Equal(26, (Profile with { BirthDate = new DateOnly(2000, 2, 29) }).AgeOn(today));
        Assert.Null((Profile with { BirthDate = null }).AgeOn(today));
        Assert.Null(Profile.AgeOn(new DateOnly(1999, 12, 31)));
    }

    [Theory]
    [InlineData("ACTIVE", 2, 3, true)]
    [InlineData("ACTIVE", 2, 4, false)]
    [InlineData("ACTIVE", 1, 3, false)]
    [InlineData("ACTIVE", null, 3, false)]
    [InlineData("ACTIVE", 2, null, false)]
    [InlineData("INACTIVE", 2, 3, false)]
    [InlineData(null, 2, 3, false)]
    public void Principal_and_fleet_boundaries_both_apply(string? status, int? fleet, int? principal, bool allowed)
    {
        var target = new CrewProfileTarget(7, status, fleet, principal);
        var scope = new CrewListScope.ForPrincipals(new([3], 2));
        Assert.Equal(allowed, CrewProfileAccess.CanRead(scope, target));
        Assert.True(CrewProfileAccess.CanRead(new CrewListScope.AllCrew(), target));
        Assert.False(CrewProfileAccess.CanRead(null, target));
    }

    [Fact]
    public async Task Query_does_not_expand_operations_and_photo_rechecks_access()
    {
        var source = new Source { Fleet = 2 };
        var service = source.Service();
        var result = await service.GetForUserAsync("user", 7, default);
        Assert.NotNull(result);
        Assert.Null(result.GovernmentNumbers);
        Assert.NotNull(await service.GetPhotoForUserAsync("user", 7, default));
        source.Fleet = 1;
        Assert.Null(await service.GetPhotoForUserAsync("user", 7, default));
        Assert.Null(await service.GetForUserAsync("user", 7, default));
    }

    [Fact]
    public async Task No_scope_or_invalid_request_never_reads_data()
    {
        var source = new Source { Role = "Admin" };
        var service = source.Service();
        Assert.Null(await service.GetForUserAsync("user", 7, default));
        Assert.Null(await service.GetPhotoForUserAsync("user", 7, default));
        source.SuperAdmin = true;
        Assert.Null(await service.GetForUserAsync("", 7, default));
        Assert.Null(await service.GetPhotoForUserAsync("user", 0, default));
        Assert.Equal(0, source.Reads);
    }

    [Fact]
    public async Task Only_superadmin_gets_inactive_profile_and_identifiers_and_id_must_match()
    {
        var source = new Source { Target = new(7, "INACTIVE", null, null) };
        var service = source.Service();
        Assert.Null(await service.GetForUserAsync("user", 7, default));
        Assert.Null(await service.GetPhotoForUserAsync("user", 7, default));
        source.SuperAdmin = true;
        Assert.NotNull((await service.GetForUserAsync("user", 7, default))?.GovernmentNumbers);
        Assert.NotNull(await service.GetPhotoForUserAsync("user", 7, default));
        Assert.Null(await service.GetForUserAsync("user", 8, default));
        Assert.Null(await service.GetPhotoForUserAsync("user", 8, default));
    }

    // Deliberately returns data regardless of scope to exercise the Application authorization check.
    private sealed class Source : ISuperAdminAccessReader, IOperationsFleetReader, ICrewAccessReader, ICrewProfileReader
    {
        public CrewProfileTarget Target { get; init; } = new(7, "ACTIVE", 2, null);
        public int? Fleet { get; set; }
        public bool SuperAdmin { get; set; }
        public string Role { get; init; } = "Query";
        public int Reads { get; private set; }

        public CrewProfileService Service() => new(new CrewScopeResolver(this, this, this), this);
        public Task<bool> IsSuperAdminAsync(string userId, CancellationToken ct) => Task.FromResult(SuperAdmin);
        public Task<OperationsFleetAssignment> FindAssignmentAsync(string userId, CancellationToken ct) =>
            Task.FromResult<OperationsFleetAssignment>(Fleet is int id
                ? new OperationsFleetAssignment.Assigned(id) : new OperationsFleetAssignment.None());
        public Task<List<string>> GetAccessNamesAsync(string userId, CancellationToken ct) =>
            Task.FromResult<List<string>>([Role]);
        public Task<int[]?> PrincipalSelectionAsync(string id, CancellationToken ct) => Task.FromResult<int[]?>(null);
        public Task<int[]?> InheritedPrincipalSelectionAsync(string id, CancellationToken ct) => Task.FromResult<int[]?>(null);

        public Task<ScopedCrewResult<CrewProfile>?> ReadAsync(int id, CrewListScope scope, CancellationToken ct)
        {
            Reads++;
            return Task.FromResult<ScopedCrewResult<CrewProfile>?>(new(Target, Profile));
        }

        public Task<ScopedCrewResult<CrewPhoto>?> ReadPhotoAsync(int id, CrewListScope scope, CancellationToken ct)
        {
            Reads++;
            return Task.FromResult<ScopedCrewResult<CrewPhoto>?>(new(Target, new([1], "image/jpeg")));
        }
    }
}
