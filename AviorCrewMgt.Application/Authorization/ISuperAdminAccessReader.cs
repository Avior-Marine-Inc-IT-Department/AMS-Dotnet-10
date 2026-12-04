namespace AviorCrewMgt.Application.Authorization;

public interface ISuperAdminAccessReader
{
    Task<bool> IsSuperAdminAsync(string userId, CancellationToken cancellationToken);
}
