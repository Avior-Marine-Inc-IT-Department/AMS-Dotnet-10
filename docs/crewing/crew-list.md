# Crew list

Opening /Crew invokes CrewController.Index. CrewListService resolves the account's scope before each read. CrewListReader applies the scope in SQL to both results and filter choices. The default order is surname, first name, middle name and ID.

Search matches literal terms across names, AMS number and SRN. Filters narrow the accessible set by current fleet, rank, principal, vessel, Avior status, employment and positive legacy TotalAlert counts. The displayed current principal may differ from the effective principal used for authorization. The list reads stored alerts without recalculating expiry. Sorting uses a fixed set of expressions. SQL returns 10, 25, 50 or 100 records per page.

Search posts an antiforgery-protected form. A user-bound ASP.NET Core Data Protection token retains the query, sort and page through profile navigation for 30 minutes. Expired state returns to the default list. Access previews submit directly to the preview action and omit profile links. Add, edit and delete remain disabled pending their workflows.

| Scope | Records returned |
| --- | --- |
| SuperAdmin | All rows in dbo.People, including inactive crew |
| Operations fleet | ACTIVE crew whose FleetID matches the assignment |
| Across fleets | ACTIVE crew with a fleet |
| Principal selection | ACTIVE crew with a fleet and a matching effective principal, within the operator's fleet when applicable |

EmploymentStatus determines whether someone is active. AviorStatus determines how to find the principal. ON-BOARD and ASSIGNED use the current PrincipalID. Other statuses use the principal on the contract with the latest dated sign-on or sign-off event. The higher contract ID breaks a date tie. With no qualifying contract, that person cannot match a principal selection.

[Crew list SQL](../../AviorCrewMgt.Infrastructure/Crewing/CrewListReader.cs) · [Access precedence](../authorization/crew-scope.md)
