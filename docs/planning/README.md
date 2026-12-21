# Planning

[Documentation index](../README.md)

**Classification:** Business module

**Status:** Planned.

## Purpose and responsibilities

Plan and coordinate crew assignments, vessel crew movements and documents required for planned deployments.

## Functional requirements

| Capability | Status |
| --- | --- |
| Sign-on and sign-off assignments | Planned |
| Vessel transfer assignments | Planned |
| Vessel crew changes | Planned |
| Generate letters of assignment | Planned |

## Business workflow and rules

Planning owns the planning workflow for crew movements and coordinates with the crew assignment and contract data owned by Crewing. Define steps from planning through confirmation and execution, including how sign-on, sign-off and transfer affect status and contracts. Identify which operations can be amended and which require a privileged reversal.

## Data and access permissions

`CrewAssignments` and `CrewContracts` are known existing tables used by crew list queries. Verify their write schema, vessel reference tables, event dates and relationships. Crew visibility can use the existing scope policy; assignment, crew change and document generation require confirmed operation permissions.

## Module dependencies

Use [Crewing](../crewing/README.md) services for crew selection and lifecycle information, [Fleet Management](../fleet-management/README.md) for vessel, fleet, principal, rank and port reference data, and [Administration](../administration/README.md) for authorized corrections. Coordinate multi-module writes through application workflows and transaction boundaries.

## Requirements to confirm

Assignment states, crew event sequencing, date validation, conflict prevention, transfer rules, approval and reversal, contract effects, and letter of assignment templates and generation requirements.
