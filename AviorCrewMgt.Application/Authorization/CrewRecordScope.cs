using System.Collections.Generic;
using System.Linq;

namespace AviorCrewMgt.Application.Authorization;

public sealed class CrewRecordScope
{
    private readonly HashSet<int> _principalIds;

    private CrewRecordScope(int? fleetId, bool allPrincipals, int[] principalIds)
    {
        FleetId = fleetId;
        AllPrincipals = allPrincipals;
        _principalIds = new HashSet<int>(principalIds);
    }

    public int? FleetId { get; }
    public bool AllPrincipals { get; }
    public static CrewRecordScope NoCrew { get; } = new(null, false, []);

    public static CrewRecordScope ForWholeFleet(int fleetId)
    {
        return new CrewRecordScope(fleetId, true, []);
    }

    public static CrewRecordScope ForPrincipals(int fleetId, params int[] principalIds)
    {
        return CreatePrincipalGrant(fleetId, principalIds);
    }

    public static CrewRecordScope ForPrincipalsAcrossFleets(params int[] principalIds)
    {
        return CreatePrincipalGrant(null, principalIds);
    }

    private static CrewRecordScope CreatePrincipalGrant(int? fleetId, int[] principalIds)
    {
        if (principalIds is null || principalIds.Length == 0)
        {
            throw new System.ArgumentException(
                "A principal-specific grant requires at least one principal ID.",
                nameof(principalIds));
        }

        return new CrewRecordScope(fleetId, false, principalIds);
    }

    public bool Covers(int? crewFleetId, int? effectivePrincipalId)
    {
        if (crewFleetId is null)
        {
            return false;
        }

        if (FleetId.HasValue && FleetId != crewFleetId)
        {
            return false;
        }

        return AllPrincipals ||
            (effectivePrincipalId is int id && _principalIds.Contains(id));
    }

    public static bool AnyCovers(
        IEnumerable<CrewRecordScope> grants,
        int? crewFleetId,
        int? effectivePrincipalId)
    {
        return grants.Any(grant => grant.Covers(crewFleetId, effectivePrincipalId));
    }
}