using System.Data;
using AviorCrewMgt.Application.Authorization;
using Microsoft.Data.SqlClient;

namespace AviorCrewMgt.Infrastructure.Crewing;

internal static class CrewScopeSql
{
    // Both callers alias People as p. Only principal scopes need the contract lookup.
    public static string Filter(SqlCommand command, CrewListScope scope)
    {
        const string active = "WHERE p.EmploymentStatus = N'ACTIVE' AND p.FleetID IS NOT NULL";
        switch (scope)
        {
            case CrewListScope.AllCrew:
                return "WHERE 1 = 1";
            case CrewListScope.ActiveCrewAcrossFleets:
                return active;
            case CrewListScope.ActiveCrewInFleet fleet:
                command.Parameters.Add("@fleetId", SqlDbType.Int).Value = fleet.FleetId;
                return active + " AND p.FleetID = @fleetId";
            case CrewListScope.ForPrincipals(var selection):
                var parameters = new List<string>();
                foreach (var id in selection.PrincipalIds)
                {
                    var name = "@p" + parameters.Count;
                    command.Parameters.Add(name, SqlDbType.Int).Value = id;
                    parameters.Add(name);
                }
                command.Parameters.Add("@boundaryFleet", SqlDbType.Int).Value =
                    (object?)selection.FleetId ?? DBNull.Value;
                var ids = parameters.Count == 0 ? "NULL" : string.Join(",", parameters);
                return $"""
                    CROSS APPLY (SELECT CASE WHEN p.AviorStatus IN (N'ON-BOARD', N'ASSIGNED')
                        THEN p.PrincipalID ELSE (
                            SELECT TOP (1) c.PrincipalID
                            FROM dbo.CrewContracts c
                            JOIN dbo.CrewAssignments a ON a.CrewAssignmentID = c.CrewAssignmentID
                                AND a.CrewID = c.CrewID
                            CROSS APPLY (SELECT MAX(d) AS eventDate
                                FROM (VALUES(a.SignOnDate),(a.SignOffDate)) dates(d)) e
                            WHERE c.CrewID = p.ID AND e.eventDate IS NOT NULL
                            ORDER BY e.eventDate DESC, c.CrewContractID DESC
                        ) END AS EffectivePrincipalID) accessScope
                    {active} AND (@boundaryFleet IS NULL OR p.FleetID = @boundaryFleet)
                        AND accessScope.EffectivePrincipalID IN ({ids})
                    """;
            default:
                throw new ArgumentOutOfRangeException(nameof(scope));
        }
    }
}
