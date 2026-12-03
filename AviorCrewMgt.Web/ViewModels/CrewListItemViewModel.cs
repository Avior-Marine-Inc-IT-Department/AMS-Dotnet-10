namespace AviorCrewMgt.Web.ViewModels;

public sealed record CrewListItemViewModel(
    string LastName,
    string FirstName,
    string MiddleName,
    int? FleetId,
    string? EmploymentStatus);