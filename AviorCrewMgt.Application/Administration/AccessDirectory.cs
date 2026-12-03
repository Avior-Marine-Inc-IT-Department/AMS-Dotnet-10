namespace AviorCrewMgt.Application.Administration;

public sealed record DirectoryEntry(string Id, string Name);
public sealed record AssignmentEntry(string Id, string Name, bool Assigned);
public sealed record AccessDirectory(string Section, IReadOnlyList<DirectoryEntry> Entries,
    DirectoryEntry? Selected, IReadOnlyList<AssignmentEntry> Groups,
    IReadOnlyList<AssignmentEntry> Roles, IReadOnlyList<AssignmentEntry> Members);
