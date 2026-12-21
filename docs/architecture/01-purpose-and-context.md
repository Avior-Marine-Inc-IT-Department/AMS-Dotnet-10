# Purpose and system context

[Architecture index](../architecture.md)

## 1. Purpose and scope

AviorCrewMgt is Avior Marine's internal crewing management application, being migrated from OLD AMS to ASP.NET Core on .NET 10. The migration modernizes the application architecture and user interface while preserving existing business functionality and data compatibility.

### 1.1 Migration objectives

- Apply SOLID principles and object-oriented programming practices to improve maintainability, reduce duplication and simplify unnecessarily complex code inherited from OLD AMS. Prioritize readability and correctness when reducing the volume of code.
- Move business logic and workflow orchestration out of MVC controllers and into service classes. Use interfaces to define contracts between components and support dependency injection and testing. Controllers handle HTTP requests, input validation, service invocation and responses.
- Modernize the frontend to improve navigation, visual consistency, responsiveness and usability. Use purposeful animations and transitions to provide smooth interactions while maintaining a responsive interface.

### 1.2 Legacy compatibility

NEW AMS will initially follow the existing OLD AMS data models and SQL Server schema on a one-to-one basis. Developers must study the legacy schema and business rules before implementing changes. Approved additive application-owned extensions may be introduced during development. Gradual improvements to legacy structures are planned after cutover, following technical evaluation and project lead approval, with compatibility and data integrity assessed before implementation. See [data architecture](03-data-architecture.md).

### 1.3 Architectural authority

The project adopts controlled flexibility. Established project boundaries, SOLID principles, separation of responsibilities and implementation conventions are mandatory developer standards. Exceptions require a documented technical justification and project lead approval. When an exception establishes a new architectural direction, update this document to reflect the approved decision.

### 1.4 Intended use

This document guides developers on project responsibilities, application boundaries, data ownership, security and implementation conventions. It records the approved architectural standards alongside the current implementation and planned development direction. Future capabilities and unresolved decisions are identified explicitly. The individual [module guides](../README.md) document detailed behavior.

## 2. System context

```mermaid
flowchart LR
    Staff[Avior Marine staff] -->|HTTPS| New[NEW AMS]
    Associated[Authorized principals, crew and clients] -.->|Planned access| New
    New -->|Current testing| Test[(Test SQL Server .100)]
    Old[OLD AMS] -->|Current production| Prod[(Production SQL Server .200)]
    New -.->|After complete cutover| Future[(Final production database TBD)]
```

### 2.1 Users and access boundary

NEW AMS is an internal Avior Marine application intended for staff and authorized people affiliated with the company. Principals, crew members and clients will also have application access appropriate to their responsibilities. The exact onboarding process, permissions, accessible features and access mechanism for these associated users remain to be defined. The system is intended for an authorized organizational audience.

### 2.2 Intended functional scope

| Module | Intended capabilities |
| --- | --- |
| Crewing | Crew list, crew assignments, crew contracts, former and current crew records |
| Recruitment | Applicants, online application form, forwarding recruitment-approved applicants to Crewing for approval |
| Training | Booking training schedules |
| Planning | Sign-on, sign-off and vessel transfer assignments, vessel crew changes, generation of letters of assignment |
| Administration | Undo crew changes, delete uploaded contracts, reactivate inactive records and other authorized administrative operations |
| Fleet Management | Add and update ranks, principals, vessels, flag state matrix, ports and related reference data |
| Allotment | Allotment workflows, detailed requirements pending |
| Activities | PNI, deferred items, complaints, NRE crew and travel; detailed workflows and terminology pending |
| Reports | Crew exports and related reports |

This table defines the intended scope of the completed NEW AMS. See [current functional modules](02-application-design.md#5-current-functional-modules) for implemented capabilities. The recruitment handoff establishes a business workflow from Recruitment to Crewing, with a separate Crewing approval step. The online application form's audience and access mechanism remain to be confirmed.

### 2.3 Transition from OLD AMS

OLD AMS remains the operational system while NEW AMS is being developed and tested. NEW AMS will enter operational use upon completion through a complete system cutover. The final production database, completion and acceptance criteria, go-live procedure and rollback plan remain pending. OLD AMS is the source of legacy models and schema conventions.

### 2.4 External systems and scheduled processing

No external application integrations are currently identified. Integrations may be introduced where an actual business need is established. Scheduled maintenance jobs are planned for future implementation, including crew age and document expiry processing.
