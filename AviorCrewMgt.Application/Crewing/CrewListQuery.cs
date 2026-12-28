namespace AviorCrewMgt.Application.Crewing;

public sealed record CrewListQuery
{
    public string? Search { get; init; }
    public int? Fleet { get; init; }
    public int? Rank { get; init; }
    public int? Principal { get; init; }
    public int? Vessel { get; init; }
    public string? Status { get; init; }
    public string? Employment { get; init; }
    public bool AlertsOnly { get; init; }
    public string Sort { get; init; } = "Name";
    public int Page { get; init; } = 1;
    public int Size { get; init; } = 25;

    public CrewListQuery Normalize() => this with
    {
        Page = Math.Max(1, Page),
        Size = Size is 10 or 25 or 50 or 100 ? Size : 25,
        Search = string.IsNullOrWhiteSpace(Search) ? null : Search.Trim(),
        Sort = Sort is "First" or "Rank" or "Status" or "Principal" or "Alerts" or "Descending" ? Sort : "Name"
    };

    public int FilterCount => new object?[] { Fleet, Rank, Principal, Vessel, Status, Employment }
        .Count(value => value != null) + (AlertsOnly ? 1 : 0);
}

public sealed record CrewListOption(string Field, string Value, string Label);

public sealed record CrewListEntry(
    int Id, string Name, string? AmsNumber, string? Rank, string? Fleet, string? Principal,
    string? Vessel, string? Status, string? Employment, int? Alerts);

public sealed record CrewListPage(CrewListQuery Query, IReadOnlyList<CrewListEntry> Rows,
    IReadOnlyList<CrewListOption> Options, int Total)
{
    public int PageCount => Math.Max(1, (int)Math.Ceiling((double)Total / Query.Size));
}
