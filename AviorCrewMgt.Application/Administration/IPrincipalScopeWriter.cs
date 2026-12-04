namespace AviorCrewMgt.Application.Administration;

public interface IPrincipalScopeWriter
{
    Task SetPrincipalsAsync(string actor,string user,bool restricted,int[] ids,string revision,CancellationToken ct);
    Task SaveGroupPrincipalsAsync(string actor, int id, int[] ids, string revision, CancellationToken ct);
}
