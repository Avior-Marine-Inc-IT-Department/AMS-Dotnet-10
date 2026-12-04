namespace AviorCrewMgt.Application.Authorization;

public interface IOperationsFleetReader
{
    Task<OperationsFleetAssignment> FindAssignmentAsync(string userId, CancellationToken cancellationToken);
}
