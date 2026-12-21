# Activities

[Documentation index](../README.md)

**Classification:** Business module

**Status:** Planned. Detailed activity workflows are pending.

## Purpose and responsibilities

Manage activity-related records included in the legacy AMS scope. Each category requires its own business rules and access requirements.

## Functional requirements

| Activity category | Status |
| --- | --- |
| PNI | Planned |
| Deferred items | Planned |
| Complaints | Planned |
| NRE crew | Planned |
| Travel | Planned |

## Business workflows and rules

Confirm the meaning, record lifecycle, responsible staff, required actions and approval or escalation workflow for each category. The category names reflect the confirmed scope; their detailed terminology and behavior require legacy verification.

## Data and access permissions

Verify tables and relationships for each activity type, including any links to crew records and supporting documents. Define read and write grants per category. Legacy migration notes identify PNI as an area associated with activities and legal matters; confirm its exact responsibilities and permissions.

## Module dependencies

Use [Crewing](../crewing/README.md) contracts for authorized crew data when an activity is associated with a crew member. Establish additional dependencies from confirmed workflows and apply [Authorization](../authorization/README.md) per operation.

## Requirements to confirm

Activity terminology, fields, status transitions, attachments, deadlines, responsible users, approvals, history, reporting and any particular visibility restrictions.
