# Training

[Documentation index](../README.md)

**Classification:** Business module

**Status:** Planned.

## Purpose and responsibilities

Manage training schedules and bookings for applicable crew or trainees.

## Functional requirements

| Capability | Status |
| --- | --- |
| Training schedules available for booking | Planned |
| Booking training schedules | Planned |
| Booking changes, cancellation, attendance and completion | Requirements to confirm |

## Business workflow and rules

The confirmed workflow concerns selecting and booking a training schedule. Determine how availability is established, who is eligible, when a booking is confirmed and how conflicts or cancellations are handled.

## Data and access permissions

Verify legacy training schedule, provider, course and booking tables and relationships. The current authorization system recognizes Training as a crew reader role. Confirm distinct permissions to maintain schedules and create, change or cancel bookings.

## Module dependencies

Reuse [Crewing](../crewing/README.md) contracts for authorized crew lookup. Confirm whether [Recruitment](../recruitment/README.md) applicants can book training and whether training outcomes affect crewing or planning decisions. Apply centralized [Authorization](../authorization/README.md) policies.

## Requirements to confirm

Training types, eligible participants, schedule ownership, capacity and date rules, booking approval, attendance, completion, cancellation and reporting.
