using System;
using System.Collections.Generic;
using System.Linq;

namespace AviorCrewMgt.Application.Authorization;

public enum CrewAction
{
    Read,
    Edit,
    Create
}

public sealed class ActiveCrewGrant
{
    private readonly CrewRecordScope? _scope;

    private ActiveCrewGrant(CrewAction action, CrewRecordScope? scope)
    {
        Action = action;
        _scope = scope;
    }

    public static bool Allows(
    IEnumerable<ActiveCrewGrant> grants,
    CrewAction requestedAction,
    int? crewFleetId,
    int? effectivePrincipalId,
    CrewRecordScope? accountBoundary = null)
    {
        if (crewFleetId is null)
        {
            return false;
        }

        if (accountBoundary is not null &&
            !accountBoundary.Covers(crewFleetId, effectivePrincipalId))
        {
            return false;
        }

        return grants.Any(grant =>
            (grant.Action == requestedAction ||
             (grant.Action == CrewAction.Edit && requestedAction == CrewAction.Read)) &&
            (grant._scope is null ||
             grant._scope.Covers(crewFleetId, effectivePrincipalId)));
    }

    public CrewAction Action { get; }

    public static ActiveCrewGrant ForAllActiveCrew(CrewAction action)
    {
        return new ActiveCrewGrant(action, null);
    }

    public static ActiveCrewGrant ForScope(CrewAction action, CrewRecordScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        return new ActiveCrewGrant(action, scope);
    }
}