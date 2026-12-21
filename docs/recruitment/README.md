# Recruitment

[Documentation index](../README.md)

**Classification:** Business module

**Status:** Planned.

## Purpose and responsibilities

Manage applicants and the recruitment approval process, including the online application form. Forward recruitment-approved applicants to Crewing for separate approval.

## Functional requirements

| Capability | Status |
| --- | --- |
| Applicant records | Planned |
| Online application form | Planned |
| Recruitment review and approval | Planned |
| Handoff to Crewing for approval | Planned |

## Business workflow

```mermaid
flowchart TD
    Application[Application submitted] --> Applicant[Applicant record]
    Applicant --> Review[Recruitment review]
    Review --> Approved[Recruitment-approved applicant]
    Approved --> Handoff[Forward to Crewing]
    Handoff --> CrewReview[Crewing review and approval]
```

The diagram represents the confirmed successful path. Rejection, revision, cancellation, duplicate detection and crew record creation need definition. Recruitment approval and Crewing approval are separate decisions.

## Data and access permissions

Verify applicant tables, form fields, attachments, review statuses and crew links against OLD AMS. Confirm the online form's audience and access mechanism, recruitment approver permissions and information shared with Crewing. The existing Recruitment crew reader role does not establish applicant-management permissions.

## Module dependencies

Use [Crewing](../crewing/README.md) application contracts for the applicant handoff and existing crew lookup. Apply [Identity](../identity/README.md) and [Authorization](../authorization/README.md) policies according to the final submission and review processes.

## Requirements to confirm

Who can submit, edit, approve and reject applications; required fields and documents; status transitions; repeated applications; Crewing's approval outcome; and the point at which an applicant becomes a crew record.
