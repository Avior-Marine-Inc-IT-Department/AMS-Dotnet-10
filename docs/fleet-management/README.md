# Fleet Management

[Documentation index](../README.md)

**Classification:** Business module

**Status:** Planned. Existing fleet and principal reference data already supports access policies.

## Purpose and responsibilities

Maintain fleet-related operational reference data. Provide reusable reference lookups to consuming modules through application contracts.

## Functional requirements

| Capability | Status |
| --- | --- |
| Add and update ranks | Planned |
| Add and update principals | Planned |
| Add and update vessels | Planned |
| Maintain flag state matrix | Planned |
| Add and update ports | Planned |
| Maintain fleets and other reference data | Detailed requirements to confirm |

## Business workflow and rules

Maintain authoritative reference data while preserving legacy identifiers and relationships. Establish validation and duplicate rules for each entity, including effects of changes on crew, contracts, assignments and access. Registry principal IDs are meaningful authorization boundaries.

## Data and access permissions

`Fleets` and `Principals` are verified existing tables. Verify exact legacy tables and column rules for ranks, vessels, flag state matrix and ports. Confirm which roles can maintain each entity and whether specific changes require approval or history tracking. Reference read access and editing are separate capabilities.

## Module dependencies

[Crewing](../crewing/README.md) and [Planning](../planning/README.md) consume reference information. [Authorization](../authorization/README.md) and [Access Administration](../access-administration/README.md) depend on stable fleet and principal records. Evaluate these effects when changing reference data.

## Requirements to confirm

Ownership and permissions per entity, required fields, validation and uniqueness, status and retirement rules, relationship constraints and legacy references that must remain valid.
