namespace AviorCrewMgt.Application.Crewing;

public sealed record CrewPlacement(int Id, string Code, string? Name);

public sealed record GovernmentNumbers(string? Sss, string? PhilHealth, string? PagIbig, string? Tin);

public sealed record CrewProfile
{
    public required int Id { get; init; }
    public string? AmsNumber { get; init; }
    public string? Srn { get; init; }
    public required string LastName { get; init; }
    public required string FirstName { get; init; }
    public required string MiddleName { get; init; }
    public DateOnly? BirthDate { get; init; }
    public string? BirthPlace { get; init; }
    public string? Gender { get; init; }
    public string? CivilStatus { get; init; }
    public string? MothersMaidenName { get; init; }
    public string? Address { get; init; }
    public string? City { get; init; }
    public string? Email { get; init; }
    public string? ContactNumber { get; init; }
    public CrewPlacement? Rank { get; init; }
    public CrewPlacement? Fleet { get; init; }
    public CrewPlacement? Principal { get; init; }
    public CrewPlacement? Vessel { get; init; }
    public string? AviorStatus { get; init; }
    public string? EmploymentStatus { get; init; }
    public string? CrewStatus { get; init; }
    public DateOnly? Availability { get; init; }
    public bool SelectedForPlanning { get; init; }
    public bool Planned { get; init; }
    public string? Remarks { get; init; }
    public string? RemarksDescription { get; init; }
    public GovernmentNumbers? GovernmentNumbers { get; init; }
    public bool HasPhoto { get; init; }

    public int? AgeOn(DateOnly businessDate)
    {
        if (BirthDate is not { } birth || birth > businessDate) return null;
        int years = businessDate.Year - birth.Year;
        return birth.AddYears(years) > businessDate ? years - 1 : years;
    }
}

public sealed record CrewPhoto(byte[] Content, string? ContentType);
