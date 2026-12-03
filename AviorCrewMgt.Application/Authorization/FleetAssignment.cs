using System.Collections.Generic;

namespace AviorCrewMgt.Application.Authorization;

public abstract record OperationsFleetAssignment
{
    private OperationsFleetAssignment() { }

    public sealed record None : OperationsFleetAssignment;
    public sealed record Assigned(int FleetId) : OperationsFleetAssignment;
    public sealed record Invalid : OperationsFleetAssignment;

    public static OperationsFleetAssignment FromMemberships(
        IReadOnlyList<int?> matchedFleetIds)
    {
        return matchedFleetIds.Count switch
        {
            0 => new None(),
            1 when matchedFleetIds[0] is int fleetId => new Assigned(fleetId),
            _ => new Invalid()
        };
    }
}