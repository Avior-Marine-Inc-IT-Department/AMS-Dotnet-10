using System.Globalization;
using AviorCrewMgt.Application.Crewing;

namespace AviorCrewMgt.Web.ViewModels;

public sealed class BeneficiaryViewModel(int crewId, BeneficiaryProfile profile, DateOnly today)
{
    public int CrewId => crewId;
    public bool CanReveal => profile.CanRevealAccounts;
    public IReadOnlyList<CrewBeneficiary> Beneficiaries => profile.Records.Beneficiaries;
    public IReadOnlyList<AllotmentInstruction> Instructions => profile.Records.Instructions;

    public bool ShowSpecial => profile.Records.IsFleetC || Instructions.Any(i => i.SpecialAllowance != 0);
    public string Age(CrewBeneficiary person) => person.AgeOn(today)?.ToString() ?? "—";
    public static string Money(decimal amount) => amount.ToString("N2", CultureInfo.InvariantCulture);
    public static string Name(CrewBeneficiary person) => string.Join(" ",
        new[] { person.FirstName, person.MiddleName, person.LastName }.Where(s => !string.IsNullOrWhiteSpace(s)));
}
