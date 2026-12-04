namespace AviorCrewMgt.Application.Administration;

public interface IMembershipWriter
{
    Task ChangeAsync(string actor, string operation, string target, string related, bool assign, CancellationToken ct);
}
