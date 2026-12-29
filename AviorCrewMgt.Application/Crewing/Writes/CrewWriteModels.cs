using AviorCrewMgt.Application.Authorization;

namespace AviorCrewMgt.Application.Crewing.Writes;

public sealed record CrewVersion
{
    private CrewVersion(string token) => Token = token;
    public string Token { get; }

    public static CrewVersion? Parse(string? token)
    {
        Span<byte> bytes = stackalloc byte[8];
        return token is { Length: 12 } && Convert.TryFromBase64String(token, bytes, out var n)
            && n == 8 && Convert.ToBase64String(bytes) == token ? new(token) : null;
    }

    public static CrewVersion FromDatabase(byte[] bytes) =>
        Parse(Convert.ToBase64String(bytes)) ?? throw new ArgumentException("Expected an eight-byte rowversion.");
}

public enum CrewWriteOutcome { Invalid, Unavailable, Forbidden, Conflict, Unchanged, Applied, Failed }
public enum CrewOperation { ChangeAddress, PersonalDetails, Employment, Placement, Remark, Photo }
public enum CrewChangedField { Address, City, EmploymentStatus, LastName, FirstName, MiddleName, SRNnumber, SeaCrewNumber, Bday, Age, BPlace, Gender, CivilStatus, MotherMaiden, ContactNumber, EmailAddress, SSS, PhilHealth, Pagibig, TIN, CrewStatus, Availability, RankID, FleetID, PrincipalID, VesselID, AviorStatus, Remarks, ExtraRemark, Photo, ServicePlacement }
public sealed record CrewWriteResult(CrewWriteOutcome Outcome, CrewVersion? Version = null, Guid? EventId = null, CrewWarning Warnings = CrewWarning.None);
public sealed record CrewWriteRequest(Guid OperationId, int CrewId, string ExpectedVersion);
public sealed record ChangeAddress(CrewWriteRequest Request, string Address, string City) : ICrewCommand
{
    public override string ToString() => nameof(ChangeAddress);
}

public sealed record CrewWriteAccess(CrewListScope? Scope, bool Training, bool Query = false)
{
    internal bool IsOperations => Scope is CrewListScope.ActiveCrewInFleet { FleetId: > 0 }
        or CrewListScope.ForPrincipals { Selection.FleetId: > 0 };

    public bool CanRevealGovernment(CrewProfileTarget target) =>
        CrewProfileAccess.CanRead(Scope, target) &&
        (Scope is CrewListScope.AllCrew || IsOperations || Query || Training && target.FleetId == 8);

    public bool CanViewPersonalAudit(CrewProfileTarget target) =>
        (Scope is CrewListScope.AllCrew || IsOperations) && CrewProfileAccess.CanRead(Scope, target);

    public bool Allows(CrewOperation operation, CrewProfileTarget target)
    {
        if (operation != CrewOperation.ChangeAddress || !CrewProfileAccess.CanRead(Scope, target)) return false;
        if (Scope is CrewListScope.AllCrew) return true;
        if (target.FleetId is not > 0) return false;
        var fleet = Scope switch
        {
            CrewListScope.ActiveCrewInFleet operations => operations.FleetId,
            CrewListScope.ForPrincipals { Selection.FleetId: int assigned } => assigned,
            _ when Training => 8,
            _ => 0
        };
        if (fleet <= 0) return false;

        var grant = ActiveCrewGrant.ForScope(CrewAction.Edit, CrewRecordScope.ForWholeFleet(fleet));
        return ActiveCrewGrant.Allows([grant], CrewAction.Edit, target.FleetId, target.EffectivePrincipalId);
    }
}

public sealed record CrewWriteState(CrewWriteAccess Access, CrewProfileTarget Target, CrewVersion Version,
    string? Address, string? City, bool HasNre)
{
    public override string ToString() => nameof(CrewWriteState);
}

// Success events double as receipts. Never put free-form request data in activity logs.
public sealed record CrewWriteEvent(Guid EventId, Guid OperationId, string ActorId, int CrewId,
    CrewOperation Operation, DateTimeOffset OccurredUtc, CrewVersion Before, CrewVersion After,
    IReadOnlyList<CrewChangedField> Fields);

public sealed record CrewWriteReceipt(Guid EventId, CrewVersion Version, bool SameRequest);

public interface ICrewWriteTransaction : IAsyncDisposable
{
    Task<CrewWriteState?> LockAsync(string actorId, int crewId, CancellationToken ct);
    Task<CrewWriteReceipt?> FindReceiptAsync(string actorId, ICrewCommand command, CancellationToken ct);
    Task<CrewVersion?> UpdateAddressAsync(ChangeAddress command, bool deactivate, CancellationToken ct);
    Task AppendAsync(CrewWriteEvent entry, ICrewCommand command, CancellationToken ct);
    Task CommitAsync(CancellationToken ct);
}

public interface ICrewWriteStore
{
    // Disposing without commit rolls back business changes and the success event together.
    Task<ICrewWriteTransaction> BeginAsync(CancellationToken ct);
}

public interface ICrewWriteActivity
{
    void Record(CrewOperation operation, Guid operationId, string actorId, int crewId, CrewWriteOutcome outcome);
}
