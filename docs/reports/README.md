# Reports

[Documentation index](../README.md)

**Classification:** Business module

**Status:** Planned. Crew export is the confirmed principal requirement.

## Purpose and responsibilities

Produce authorized reports and exports from AMS data. Reuse authoritative data retrieval and business rules from the modules that own the underlying records.

## Functional requirements

| Capability | Status |
| --- | --- |
| Export crew information | Planned |
| Additional reports, management reporting and KPIs | Requirements to confirm |

## Business workflow and rules

Define the report type, filter criteria, output columns and format. Resolve report permissions and allowed records on the server, apply filters and generate the export using authorized data. Define any report-specific access grant explicitly. The standard crew list visibility is governed by the existing crew scope rules.

## Data and access permissions

Existing crew SQL queries depend on `People`, `CrewContracts`, `CrewAssignments` and reference data. Verify the exact dataset and fields for each report. Confirm report-generating permissions, permitted output fields and access to management reporting.

## Module dependencies

Reuse [Crewing](../crewing/README.md) query contracts and [Authorization](../authorization/README.md) policies. Consume other module contracts when specific reports require them. Specialized report queries must preserve owning modules' business semantics and scope boundaries.

## Requirements to confirm

Report names, formats, fields, filters, authorized audiences, calculations, data volumes, export limits and scheduled reporting requirements.
