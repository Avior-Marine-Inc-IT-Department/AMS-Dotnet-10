# Resolving crew list access

CrewScopeResolver evaluates the signed-in account each time its scope is requested. The order matters when a user has several memberships.

1. SuperAdmins membership grants access to the full list.
2. An invalid Operations fleet assignment denies access. A valid assignment limits the account to that fleet, including when Query is also assigned.
3. An explicit user principal selection takes precedence over the group selection. If the user inherits, the reader combines registry IDs from applicable groups.
4. An explicit empty selection denies access. If neither level supplies a selection, legacy principal names can supply registry IDs. For example, Noatun covers both 1031 and 1039.
5. Without a principal boundary, an assigned operator gets their fleet. A recognized reader role gets active crew across fleets. An unmatched account has no list access.

The Application project decides the scope. Infrastructure supplies memberships and selections through read-only interfaces. The crew list and the admin preview use the same resolution path.

[Resolver](../../AviorCrewMgt.Application/Authorization/CrewScopeResolver.cs) · [Policy](../../AviorCrewMgt.Application/Authorization/DirectoryCrewPolicy.cs) · [Precedence tests](../../tests/AviorCrewMgt.Tests/CrewScopeResolverTests.cs)
