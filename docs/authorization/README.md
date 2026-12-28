# Authorization

[Documentation index](../README.md)

**Classification:** System module

**Status:** Crew list, read-only crew profile service and SuperAdmin authorization implemented. Additional record-level policy types exist for future workflows.

## Purpose and responsibilities

Determine which business operations and records an authenticated account may access. Centralize access decisions across business modules using the approved hybrid role- and attribute-based authorization model. Require explicit module and action permissions together with the applicable record scope, and deny unauthorized operations at the server. See [Security and authorization](../architecture/04-security.md).

## Functional requirements

| Capability | Status |
| --- | --- |
| SuperAdmin membership resolution | Implemented |
| Operations fleet assignment and principal boundaries | Implemented for crew list |
| Group inheritance and legacy role fallback | Implemented for crew list |
| Active crew read, edit and create grants | Application policy foundation |
| Inactive profile, deactivation, reactivation and transfer access | Application policy foundation |
| Permissions for other business modules | To be defined |

## Business rules and workflows

Across all modules, anyone authorized to view an attachment may also download it. Apply the same record scope and attachment ownership checks to both actions on every request, including historical attachments. Upload, replacement and removal require separate authorization.

The [crew scope guide](crew-scope.md) defines current list-access precedence. Reuse `CrewScopeResolver` and the application policies. Apply access to target records before returning data or performing mutations.

Current Application policy foundations also establish:

- `ActiveCrewGrant` requires a fleet and applicable grant. Edit includes read within scope, and an account boundary constrains grants.
- `CrewProfileAccess` permits opening an inactive profile only for a SuperAdmin.
- `CrewChangeAccess` permits deactivation for SuperAdmins or authorized active crew editors. Reactivation and fleet transfer require SuperAdmin access.

The [read-only profile service](../crewing/crew-profile.md#read-only-service) applies record checks to personal details and photo reads on both Web routes. Crew change endpoints remain pending.

## Data and dependencies

The policy readers use existing account, role, group, membership, fleet and principal records. Individual principal boundaries use `AspNetUserClaims`. Group boundaries use `AviorCrewGroupPrincipalScope` where installed.

Consumes identity from [Identity](../identity/README.md) and permission configuration from [Access Administration](../access-administration/README.md). Every protected business module consumes applicable authorization policies.

## Requirements to confirm

Complete module role and action matrix, affiliated-user access, report scopes, privileged operations and the handling of permission changes during active sessions.
