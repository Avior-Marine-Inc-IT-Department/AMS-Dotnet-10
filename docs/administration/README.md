# Administration

[Documentation index](../README.md)

**Classification:** Business module

**Status:** Operational corrections are planned. Authorization policy foundations for reactivation and fleet transfer exist.

## Purpose and responsibilities

Provide authorized corrective operations when regular operational workflows require administrative intervention. Permission configuration belongs to [Access Administration](../access-administration/README.md).

## Functional requirements

| Capability | Status |
| --- | --- |
| Undo crew change | Planned |
| Delete uploaded contract | Planned |
| Reactivate inactive crew | Planned; existing authorization policy foundation |
| Fleet transfer and other permitted corrections | Requirements to confirm; fleet transfer policy foundation exists |

## Business workflow and rules

Each correction must enforce the policy for the target operation and record, and use the business service that owns the affected data. Existing `CrewChangeAccess` limits reactivation and fleet transfer to SuperAdmins. Undo and deletion require defined associated-record effects, approvals, retention and recovery rules.

## Data and access permissions

Verify affected crew, contract, uploaded file and assignment records with their owners before introducing a corrective write. The full data impact of deleting a contract upload or undoing a crew change remains unconfirmed. Define authorization and any required reason, approval or verification for each operation.

## Module dependencies

Use [Crewing](../crewing/README.md) for crew and contract maintenance, [Planning](../planning/README.md) for crew change corrections and [Authorization](../authorization/README.md) for operation-specific grants.

## Requirements to confirm

Eligible administrators, permitted corrections, approvals, audit history, reversal behavior, file deletion and retention, and handling of previously corrected or partially completed transactions.
