# Access Administration

[Documentation index](../README.md)

**Classification:** System module

**Status:** Membership and principal scope management implemented. Group scope editing requires the application-owned schema extension.

## Purpose and responsibilities

Maintain account memberships, roles, groups and principal boundaries used by authorization. Operational corrections belong to [Administration](../administration/README.md).

## Functional requirements and workflow

| Capability | Status |
| --- | --- |
| Inspect users, groups and roles | Implemented |
| Assign and remove membership and role links | Implemented |
| Create groups and roles | Implemented |
| Restrict individual principal access or restore inheritance | Implemented |
| Configure group principal selections | Implemented when scope table is present |
| Preview a user's effective crew list | Implemented |
| Complete configuration of future module permissions | To be defined |

An administrator selects a directory entry, reviews access, submits a change and can preview effective crew visibility through the same resolution path used for ordinary crew requests. See [managing access](access.md).

## Business rules and access

- The access panel requires the SuperAdmin policy.
- Membership writes recheck the actor and protect the final SuperAdmin membership.
- An explicit empty principal restriction denies crew access. Inheritance removes the individual boundary and may restore inherited access.
- Principal scope updates use revision checks to detect stale edits. Writes are transactional.
- Maintain explicit access grants and record security-relevant permission changes under the approved [audit logging standard](../architecture/04-security.md#86-audit-logging). A centralized audit system remains planned.

## Data and dependencies

Uses `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `Groups`, `ApplicationUserGroups`, `ApplicationRoleGroups`, `Principals`, `Fleets` and `AviorCrewGroupPrincipalScope`.

Depends on [Identity](../identity/README.md), [Authorization](../authorization/README.md) and the shared crew retrieval path from [Crewing](../crewing/README.md).

## Requirements to confirm

Role removal policies, access administration responsibilities, audit history and retention, and management of future module-specific permissions. Credential management belongs to Identity.
