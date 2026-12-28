using AviorCrewMgt.Application.Authorization;

namespace AviorCrewMgt.Application.Crewing;

public sealed record EmergencyContact(string? Name, string? Relationship, string? Address, string? Mobile);

public sealed record CrewBeneficiary(int Id, int CrewId, string? LastName, string? FirstName, string? MiddleName,
    DateOnly? BirthDate, string? Sex, string? Relationship, string? Address, string? ContactNumber,
    bool ForOwwa, bool ForPhilHealth, EmergencyContact Contact)
{
    public int? AgeOn(DateOnly businessDate)
    {
        if (BirthDate is not { } birth || birth > businessDate) return null;
        int years = businessDate.Year - birth.Year;
        return birth.AddYears(years) > businessDate ? years - 1 : years;
    }
}

public sealed record AllotmentInstruction(int Id, int CrewId, int Number, string? Recipient,
    string? Relationship, string? Address, string? ContactNumber, string? Bank, bool HasAccount,
    string? Type, decimal LegacyAmount, decimal Regular, decimal Extra, decimal Emergency, decimal SpecialAllowance);

public sealed record CrewBeneficiaryRecords(IReadOnlyList<CrewBeneficiary> Beneficiaries,
    IReadOnlyList<AllotmentInstruction> Instructions, bool IsFleetC);

public sealed record BeneficiaryProfile(CrewBeneficiaryRecords Records, bool CanRevealAccounts);

// Only the explicit reveal operation can return an account number.
public sealed record AllotmentAccount(int CrewId, int InstructionId, string Number)
{
    public override string ToString() => "[redacted]";
}

public interface ICrewBeneficiaryReader
{
    Task<ScopedCrewResult<CrewBeneficiaryRecords>?> ReadAsync(int crewId, CrewListScope scope, CancellationToken ct);
    Task<ScopedCrewResult<AllotmentAccount>?> ReadAccountAsync(int crewId, int instructionId,
        CrewListScope scope, CancellationToken ct);
}

public sealed class CrewBeneficiaryService(CrewScopeResolver resolver, ICrewBeneficiaryReader reader)
{
    public async Task<BeneficiaryProfile?> GetForUserAsync(string userId, int crewId, CancellationToken ct)
    {
        if (crewId <= 0 || string.IsNullOrWhiteSpace(userId)) return null;
        var scope = await resolver.ResolveAsync(userId, ct);
        if (scope == null) return null;
        var result = await reader.ReadAsync(crewId, scope, ct);
        if (result == null || result.Target.Id != crewId || !CrewProfileAccess.CanRead(scope, result.Target))
            return null;

        var records = result.Value;
        if (records.Beneficiaries.Any(b => b.CrewId != crewId) || records.Instructions.Any(i => i.CrewId != crewId))
            return null;

        return new(records, CrewProfileAccess.CanRevealAllotmentAccount(scope));
    }

    public async Task<string?> RevealAccountForUserAsync(string userId, int crewId, int instructionId, CancellationToken ct)
    {
        if (crewId <= 0 || instructionId <= 0 || string.IsNullOrWhiteSpace(userId)) return null;
        var scope = await resolver.ResolveAsync(userId, ct);
        if (scope == null || !CrewProfileAccess.CanRevealAllotmentAccount(scope)) return null;

        var result = await reader.ReadAccountAsync(crewId, instructionId, scope, ct);
        if (result == null || result.Target.Id != crewId || !CrewProfileAccess.CanRead(scope, result.Target))
            return null;
        var account = result.Value;
        return account.CrewId == crewId && account.InstructionId == instructionId &&
            !string.IsNullOrWhiteSpace(account.Number) ? account.Number : null;
    }
}
