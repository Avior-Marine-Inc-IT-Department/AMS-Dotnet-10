# Future architecture and operational readiness

[Architecture index](../architecture.md)

## 12. Future architecture

The [intended functional scope](01-purpose-and-context.md#22-intended-functional-scope) identifies the business modules planned for NEW AMS. This section records the approved future architecture direction. Individual feature requirements, scheduler and integration technology selections remain subject to technical evaluation and project lead approval.

| Area | Planned direction | Design questions to resolve |
| --- | --- | --- |
| Crew lifecycle | Migrate additional OLD AMS crewing functions | Legacy behavior, record access, data validation, and write permissions |
| Age maintenance | Calculate age from date of birth where possible; synchronize legacy stored values if required | Verify legacy schema, birthday and business date rules |
| Document expiry | Evaluate expiry using expiration dates and schedule required actions | Expiry rules, notification recipients, processing frequency and data ownership |
| Scheduled jobs | Evaluate persistent scheduling mechanisms and separate worker execution where justified | Scheduler, hosting compatibility, operational settings and job-specific reliability requirements |
| External integrations | Introduce integrations only for confirmed business needs | Required integrations, contracts, security and ownership |
| Database migration | Preserve legacy compatibility and follow the approved versioned SQL migration approach | Verify historical migrations, final database location and cutover plan |

### 12.1 Background scheduling

Evaluate persistent job scheduling tools, including Hangfire and Quartz.NET, before selecting the scheduler. Evaluate a separate worker application if hosting, availability or execution requirements justify independent processing. A web-hosted background service and an independently hosted worker are possible execution models. Verify SmarterASP's relevant hosting capabilities and operational constraints. The specific scheduling mechanism and hosting location remain undecided.

Use the standard background execution flow in [Section 6](02-application-design.md#69-background-processing). Business rules remain in Application and database access in Infrastructure. Scheduled execution invokes reusable application services independently of an MVC request and establishes the appropriate dependency scope and authorized execution context.

### 12.2 Crew age maintenance

Prefer calculating age from the verified date of birth and applicable business date when age is needed. If the OLD AMS schema or existing consuming workflows require a stored age value, synchronize that value through a scheduled process after confirming the legacy requirements. Confirm handling of missing or invalid birth dates, leap-day birthdays, applicable time zone and calendar date rules before implementation.

### 12.3 Document expiry

Determine expiry from the document's applicable expiration date. Schedule required status updates, reminders and notifications when the business rules establish the need for them. Confirm the document types, expiry definitions, advance reminder periods, responsible recipients, notification channels, actions following expiry and authoritative data owner. Keep the expiry rule in the owning Application service so interactive and scheduled evaluations are consistent.

### 12.4 Background job reliability

| Concern | Standard |
| --- | --- |
| Business rules | Reuse owning module Application services and centralize the operation rules. |
| Repeatable execution | Design recurring processing so replaying an execution preserves the intended state and does not create unintended duplicate changes or notifications. |
| Failure handling | Use controlled retries appropriate to the failure type and record failed outcomes for investigation. |
| Missed schedules | Define recovery behavior for jobs that were interrupted or missed. |
| Concurrent execution | Define execution and data consistency boundaries to prevent conflicting updates. |
| Monitoring | Record relevant execution history, outcomes and operational errors. |

Document per-job schedule, data scope, permissions, retry and concurrency rules, recovery requirements and operational ownership before implementation.

### 12.5 External integrations

No external application integrations are currently identified. Introduce an integration when a confirmed business requirement establishes its need. Define application-facing integration contracts in Application and implement the external service communication in Infrastructure. Establish authentication, configuration, data ownership, validation, error handling and monitoring for each integration.

```mermaid
flowchart LR
    Service[Application service] --> Contract[Integration interface]
    Implementation[Infrastructure implementation] -. implements .-> Contract
    Implementation --> External[External system]
```

Potential channels and services, including email or SMS, require separate requirements and technical approval before adoption.

### 12.6 Incremental module development and cutover

Develop and verify modules incrementally according to business and architectural dependencies. Reuse existing system and business module capabilities and maintain the corresponding module documentation throughout development. A possible dependency-aware development sequence is:

1. Identity, Authorization and Access Administration foundations.
2. Fleet Management and Crewing.
3. Recruitment, Training and Planning.
4. Operational Administration.
5. Allotment, Activities and Reports.
6. Integrated system verification, production readiness and complete system cutover.

The sequence is an architectural planning reference. Actual module delivery priorities remain a project planning decision. OLD AMS remains the operational system until NEW AMS completes the required functionality and undergoes the approved complete system cutover. See [Section 9](05-deployment.md).

## 13. Operational readiness

This section focuses on backup, recovery and monitoring. Other unresolved architectural and implementation choices are recorded in their relevant sections and module guides.

### 13.1 Backup and recovery

**Status:** Current backup arrangements and the final NEW AMS recovery procedure are unconfirmed.

Before NEW AMS enters production, confirm the database and applicable application-data backup arrangements, the responsible owner, backup frequency and retention, approved restore procedure and recovery requirements. Verify that backups can be restored and that the application can operate against the recovered database. Coordinate backups and recovery planning with releases that introduce database changes, as described in [Section 9](05-deployment.md#96-production-release-and-recovery-procedure).

### 13.2 Monitoring

**Status:** Assume that no dedicated operational monitoring system has been established for NEW AMS.

Application logging and centralized operational monitoring are separate capabilities. The approved security logging direction is described in [Section 8](04-security.md#86-audit-logging). Monitoring tools, health checks, alerts, job execution monitoring and operational ownership will be defined when monitoring is implemented. An immediate monitoring technology decision is unnecessary for the current architecture review.
