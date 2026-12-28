using System.Globalization;
using AviorCrewMgt.Application.Crewing;

namespace AviorCrewMgt.Web.ViewModels;

public sealed class CrewProfileViewModel(CrewProfile profile, DateOnly businessDate)
{
    public int Id => profile.Id;
    public BeneficiaryViewModel? Benefits { get; init; }
    public CrewHistoryViewModel? History { get; init; }
    public CrewContractSection? Contracts { get; init; }
    public CrewDocuments? Documents { get; init; }
    public string Name => $"{profile.LastName}, {profile.FirstName} {profile.MiddleName}".Trim();
    public string Initials => Initial(profile.FirstName) + Initial(profile.LastName);
    public bool HasPhoto => profile.HasPhoto;
    public string? EmploymentStatus => profile.EmploymentStatus?.Trim().ToUpperInvariant();
    public string? AviorStatus => profile.AviorStatus?.Trim().ToUpperInvariant();
    public string? Rank => Label(profile.Rank);

    public sealed record Field(string Label, string? Value, string? RevealKey = null);
    public sealed record Section(string Title, string Icon, params Field[] Fields);

    public Field[] Identifiers => [new("AMS No.", profile.AmsNumber), new("SRN", profile.Srn)];

    public Field[] Placement => [
        new("Fleet", Label(profile.Fleet)), new("Principal", Label(profile.Principal)),
        new("Vessel", Label(profile.Vessel)), new("Availability", Date(profile.Availability))
    ];

    public Section Personal => new("Personal information", "account",
        new("Last name", profile.LastName), new("First name", profile.FirstName),
        new("Middle name", profile.MiddleName), new("Birth date", Date(profile.BirthDate)),
        new("Age", profile.AgeOn(businessDate)?.ToString()), new("Birthplace", profile.BirthPlace),
        new("Gender", profile.Gender), new("Civil status", profile.CivilStatus),
        new("Mother’s maiden name", profile.MothersMaidenName));

    public Section Planning => new("Employment and planning", "work",
        new("Crew status", profile.CrewStatus),
        new("Selected for planning", profile.SelectedForPlanning ? "Yes" : "No"),
        new("Planned", profile.Planned ? "Yes" : "No"));

    public Section Contact => new("Contact information", "phone",
        new("Contact number", profile.ContactNumber), new("Email", profile.Email),
        new("City", profile.City), new("Address", profile.Address));

    public Section? Government => profile.GovernmentNumbers is { } numbers
        ? new("Government identifiers", "access",
            Mask("SSS", numbers.Sss, nameof(numbers.Sss)),
            Mask("PhilHealth", numbers.PhilHealth, nameof(numbers.PhilHealth)),
            Mask("Pag-IBIG", numbers.PagIbig, nameof(numbers.PagIbig)),
            Mask("TIN", numbers.Tin, nameof(numbers.Tin)))
        : null;

    public Section Remarks => new("Remarks", "notes",
        new("Remarks", profile.Remarks), new("Description", profile.RemarksDescription));

    private static Field Mask(string label, string? value, string key)
    {
        if (string.IsNullOrWhiteSpace(value)) return new(label, null);
        var digits = new string(value.Where(char.IsDigit).ToArray());
        return new(label, digits.Length > 4 ? $"•••• {digits[^4..]}" : "••••", key);
    }

    private static string? Date(DateOnly? value) => value?.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
    private static string? Label(CrewPlacement? value) =>
        string.IsNullOrWhiteSpace(value?.Name) ? value?.Code : value.Name;
    private static string Initial(string name) => StringInfo.GetNextTextElement(name.Trim()).ToUpperInvariant();
}
