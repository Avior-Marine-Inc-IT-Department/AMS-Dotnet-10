using System.Globalization;
using System.ComponentModel.DataAnnotations;
using AviorCrewMgt.Application.Authorization;
using F = AviorCrewMgt.Application.Crewing.Writes.CrewChangedField;

namespace AviorCrewMgt.Application.Crewing.Writes;

public interface ICrewCommand { CrewWriteRequest Request { get; } }

[Flags]
public enum CrewWarning { None = 0, DuplicateSrn = 1, DuplicateSeaCrew = 2, ServiceLink = 4 }

// Omitted keys are preserved. Null explicitly clears an optional value.
public sealed record EditPersonalDetails(CrewWriteRequest Request, CrewOperation Operation,
    IReadOnlyDictionary<F, string?> Changes, string? NreType = null, int? LicenseId = null,
    ProfilePhoto? Picture = null) : ICrewCommand
{
    public override string ToString() => nameof(EditPersonalDetails);
}

public sealed record ProfilePhoto(int? OriginalId, string? OriginalDigest, byte[] Bytes)
{
    public override string ToString() => nameof(ProfilePhoto);
}

public sealed record PersonalSnapshot(IReadOnlyDictionary<F, object?> Values, int? PictureId, string? Digest)
{
    public override string ToString() => nameof(PersonalSnapshot);
}

public sealed record EditProjection(CrewVersion Version, IReadOnlyDictionary<F, object?> Values,
    IReadOnlySet<F> Allowed, int? PictureId, string? Digest)
{
    public override string ToString() => nameof(EditProjection);
}

public interface IPersonalStore
{
    Task<IPersonalTransaction> BeginReadAsync(CancellationToken ct);
    Task<IPersonalTransaction> BeginPersonalAsync(CancellationToken ct);
}

public interface IPersonalTransaction : ICrewWriteTransaction
{
    Task<bool> ReadyAsync(CancellationToken ct);
    Task<IReadOnlyList<ProfileChoice>> ChoicesAsync(F field, CancellationToken ct);
    Task<IReadOnlyList<int>> BrokenLinksAsync(string actor, CancellationToken ct);
    Task<PersonalSnapshot> ReadAsync(int id, bool photo, CancellationToken ct);
    Task<(CrewWriteOutcome Outcome, CrewVersion? Version, CrewWarning Warnings)> SaveAsync(
        EditPersonalDetails edit, Dictionary<F, object?> changes, CancellationToken ct);
}

public interface IPhotoDecoder { byte[]? Clean(byte[] bytes); }

public static class PersonalRules
{
    public static bool Government(F f) => f is F.SSS or F.PhilHealth or F.Pagibig or F.TIN;
    public static CrewOperation? Group(F f) => f switch
    {
        F.EmploymentStatus => CrewOperation.Employment,
        F.RankID or F.FleetID or F.PrincipalID or F.VesselID or F.AviorStatus => CrewOperation.Placement,
        F.Remarks or F.ExtraRemark => CrewOperation.Remark,
        F.Photo => CrewOperation.Photo,
        F.LastName or F.FirstName or F.MiddleName or F.Bday or F.BPlace or F.Gender or F.CivilStatus
        or F.Address or F.City or F.MotherMaiden or F.ContactNumber or F.EmailAddress or F.SRNnumber
        or F.SeaCrewNumber or F.CrewStatus or F.Availability or F.SSS or F.PhilHealth or F.Pagibig or F.TIN
            => CrewOperation.PersonalDetails,
        _ => null
    };

    public static bool Allowed(CrewWriteState state, string? movement, F field)
    {
        if (Group(field) == null || !state.Access.Allows(CrewOperation.ChangeAddress, state.Target)) return false;
        bool admin = state.Access.Scope is CrewListScope.AllCrew;
        if (!admin && !state.Access.IsOperations)
            return field is not (F.MotherMaiden or F.Photo) && Group(field) != CrewOperation.Placement
                && !(state.HasNre && Group(field) == CrewOperation.Remark);
        bool free = movement?.Trim().ToUpperInvariant() is "ON-VACATION" or "NOT ASSIGNED";
        return field switch
        {
            F.FleetID => admin && free,
            F.LastName or F.FirstName or F.MiddleName or F.RankID or F.Availability or F.EmploymentStatus => free,
            F.AviorStatus or F.PrincipalID or F.VesselID => admin,
            F.SeaCrewNumber => state.Target.FleetId == 3,
            F.Remarks or F.ExtraRemark => admin || !state.HasNre,
            _ => true
        };
    }

    public static bool Parse(F f, string? input, bool admin, DateOnly today, out object? value)
    {
        value = null;
        if (input == null)
            return f is F.SRNnumber or F.SeaCrewNumber or F.Availability or F.MotherMaiden or F.Remarks or F.ExtraRemark
                or F.VesselID or F.PrincipalID || Government(f) || admin && (f is F.EmailAddress or F.ContactNumber);
        string s = input.Trim();
        if (s.Length == 0 || s.Contains('\0')) return false;
        if (f is F.Bday or F.Availability)
        {
            if (!DateOnly.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                || f == F.Bday && date > today) return false;
            value = date;
            return true;
        }
        if (f is F.FleetID or F.PrincipalID or F.VesselID or F.RankID)
        {
            if (!int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id <= 0) return false;
            value = id;
            return true;
        }
        if (f is not (F.EmailAddress or F.ContactNumber or F.ExtraRemark or F.MotherMaiden or F.SeaCrewNumber))
            s = s.ToUpperInvariant();
        value = s;
        if (Government(f)) return s.Length <= (f == F.SSS ? 10 : 12) && s.All(char.IsAsciiDigit);
        return f switch
        {
            F.SRNnumber => s.Length == 10 && s.All(char.IsAsciiDigit),
            F.SeaCrewNumber => s.Length <= 12,
            F.Address or F.City => s.Length <= 95,
            F.EmailAddress => new EmailAddressAttribute().IsValid(s),
            F.Gender => s is "MALE" or "FEMALE",
            F.CivilStatus => s is "SINGLE" or "MARRIED" or "SEPARATED" or "WIDOW",
            F.EmploymentStatus => s is "ACTIVE" or "INACTIVE",
            F.CrewStatus => s is "NEW CREW" or "EX-CREW",
            F.AviorStatus => s is "ON-VACATION" or "NOT ASSIGNED" or "ASSIGNED" or "ON-BOARD" or "SICKNESS",
            F.Remarks => s is "WITH HIGHER LICENSE" or "PROMOTABLE" or "DEMOTED" or "NRE" or "INJURY"
                or "P&I" or "LEGAL" or "TRANSFERRED" or "ASSESSMENT" or "PERSONAL" or "DOCUMENT UPDATE" or "GENERAL",
            F.ExtraRemark => true,
            _ => s.Length <= 50
        };
    }
}

public sealed record ProfileChoice(int Id, string Name);
