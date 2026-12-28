# Crewing

[Documentation index](../README.md)

**Classification:** Business module

**Status:** Responsive scoped crew list and read-only Personal Details screen implemented.

## Purpose and responsibilities

Own crew records, their lifecycle and reusable crew retrieval capabilities. Preserve legacy crew identifiers and the meaning of employment and assignment information.

## Functional requirements

| Capability | Status |
| --- | --- |
| Scoped crew list | Implemented |
| Current and former crew handling | Existing data and policy foundations; dedicated workflows planned |
| [Crew profiles](crew-profile.md) and record maintenance | Personal details and photo viewing implemented. Other sections and writes pending. |
| Crew assignments | Planned, coordinated with Planning |
| Crew contracts | Planned |
| Receive recruitment-approved applicants for Crewing approval | Planned |

## Business rules and workflow

- The [crew list](crew-list.md) applies the allowed crew scope in SQL. SuperAdmins see all crew, including inactive records. Other list scopes return active crew according to their grants.
- `EmploymentStatus` controls active employment classification. `AviorStatus` controls effective principal lookup. ON-BOARD and ASSIGNED use the current principal; other statuses use the latest qualifying contract event.
- The planned applicant handoff requires Recruitment approval followed by Crewing approval. Confirm how approved applicants become crew records, including required data and duplicate detection.
- Reuse existing read, edit and crew change policy foundations for profile maintenance. See [Authorization](../authorization/README.md).

## Data and dependencies

Current SQL queries read `People`, `CrewContracts` and `CrewAssignments`. Fleet and principal identifiers relate to existing `Fleets` and `Principals`. Verify the complete legacy schema before implementing writes.

Crewing owns reusable scoped crew retrieval used by [Recruitment](../recruitment/README.md), [Training](../training/README.md), [Planning](../planning/README.md) and other consumers. [Fleet Management](../fleet-management/README.md) owns reference data maintenance. [Administration](../administration/README.md) initiates authorized corrections.

## Requirements to confirm

Remaining profile fields and permissions, creation and validation rules, current/former list permissions and display fields, contract requirements, assignment lifecycle, ownership boundaries with Planning and approval/history for status and fleet changes.
