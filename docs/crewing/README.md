# Crewing

[Documentation index](../README.md)

[Personal Details editing audit](personal-details-edit-audit.md) · [Verified edit dependencies](../database/schema/personal-details-edit.md) · [Proposed shared write operations](../architecture/crew-write-operations.md)

[Crew Documents audit](crew-documents-audit.md) · [Verified document schema](../database/schema/crew-documents.md)

[Document alerts and duplicate resolution](document-alerts.md) records the OLD AMS workflow and planned incremental work.

**Classification:** Business module

**Status:** The crew list and Personal Details screen are available. The read-only Documents and Contract/Assignments tabs are available to authorized profile viewers.

## Purpose and responsibilities

Own crew records, their lifecycle and reusable crew retrieval capabilities. Preserve legacy crew identifiers and the meaning of employment and assignment information.

## Functional requirements

| Capability | Status |
| --- | --- |
| Scoped crew list | Implemented |
| Current and former crew handling | Existing data and policy foundations; dedicated workflows planned |
| [Crew profiles](crew-profile.md) and record maintenance | Personal details and photo viewing implemented. All five profile tabs are available. Writes pending. |
| [Crew Documents](crew-documents-audit.md#read-only-implementation-boundary) | Scoped browsing, search, attachment preview and download implemented. Alerts and writes pending. |
| [Contract/Assignments](contract-assignments-audit.md) | Scoped records and file streaming implemented against the [verified schema](../database/schema/contract-assignments.md). Current period, combined Crew History, preview and download implemented. Planning and writes pending. |
| [Beneficiary/Allotment](beneficiary-allotment-audit.md) | OLD AMS audit and [.100 schema checks](../database/schema/beneficiary-allotment.md) complete. [Permissions](beneficiary-allotment-audit.md#new-ams-permission-matrix) confirmed. Responsive read-only profile and separate account reveal implemented. Writes pending. |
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
