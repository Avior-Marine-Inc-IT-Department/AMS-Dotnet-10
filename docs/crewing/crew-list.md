# Crew list

Opening /Crew invokes CrewController.Index. CrewListService resolves the account's scope, asks CrewListReader for matching rows, and maps them to the list view. The reader applies the filters in SQL and orders results by surname, first name, middle name, and ID.

| Scope | Records returned |
| --- | --- |
| SuperAdmin | All rows in dbo.People, including inactive crew |
| Operations fleet | ACTIVE crew whose FleetID matches the assignment |
| Across fleets | ACTIVE crew with a fleet |
| Principal selection | ACTIVE crew with a fleet and a matching effective principal, within the operator's fleet when applicable |

EmploymentStatus determines whether someone is active. AviorStatus determines how to find the principal. ON-BOARD and ASSIGNED use the current PrincipalID. Other statuses use the principal on the contract with the latest dated sign-on or sign-off event. The higher contract ID breaks a date tie. With no qualifying contract, that person cannot match a principal selection.

[Crew list SQL](../../AviorCrewMgt.Infrastructure/Crewing/CrewListReader.cs) · [Access precedence](../authorization/crew-scope.md)
