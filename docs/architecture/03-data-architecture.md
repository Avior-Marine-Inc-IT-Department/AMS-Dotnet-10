# Data architecture

[Architecture index](../architecture.md)

## 7. Data architecture and legacy compatibility

NEW AMS uses the data models and existing relational schema of OLD AMS as its baseline. The following table lists representative current dependencies. It is a logical inventory of tables referenced by the code, with the complete schema and relationships to be documented separately when verified.

| Data area | Tables | Use |
| --- | --- | --- |
| Accounts and roles | `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims` | Legacy account verification, roles and user principal restrictions |
| Groups | `Groups`, `ApplicationUserGroups`, `ApplicationRoleGroups` | Membership, role inheritance and Operations fleet resolution |
| Crewing | `People`, `CrewContracts`, `CrewAssignments` | Crew list and contract-based effective principal lookup |
| Reference data | `Fleets`, `Principals` | Fleet and principal selection and filtering |
| NEW AMS extension | `AviorCrewGroupPrincipalScope` | Group-level principal restrictions |

### 7.1 Legacy schema baseline

Historical schema migrations were largely handled in OLD AMS. Their exact history, tooling and reproducibility are unverified. When migrating a feature, inspect the actual schema, legacy records and business behavior before creating new models or queries.

Establish a verified baseline from the approved legacy database environment, reconciled with the authoritative production schema where necessary and authorized. Record the SQL Server version and compatibility level, schema definitions, tables and columns, primary and foreign keys, indexes, constraints, views, stored procedures, functions and triggers. Record the source environment, capture date and verification status. Keep the baseline and change history under version control with schema metadata only. The complete live schema has yet to be verified.

### 7.2 Controlled schema evolution

Preserve the existing OLD AMS schema and data initially on a one-to-one basis. During development, approved additive NEW AMS structures may be introduced to support new capabilities. The `AviorCrewGroupPrincipalScope` table is an existing example. Plan gradual improvements to legacy structures after cutover, subject to technical evaluation and project lead approval. Assess the impact of proposed changes on existing data, OLD AMS and other dependencies before deployment.

### 7.3 Versioned SQL migrations

The repository uses `Microsoft.Data.SqlClient` and explicit SQL scripts. There is no Entity Framework Core `DbContext` or EF migration project. The existing [CreateGroupPrincipalScope.sql](../../AviorCrewMgt.Infrastructure/Administration/CreateGroupPrincipalScope.sql) script is currently stored in the Administration feature folder.

Adopt a central ordered migration collection under `AviorCrewMgt.Infrastructure/Database/Migrations/` for future database changes. Use a unique ascending version number and descriptive name, such as `001_CreateGroupPrincipalScope.sql` and `002_ExampleSchemaChange.sql`. The example illustrates the intended naming convention. Catalog the existing script and reconcile any application of it in each environment before migrating it into the versioned collection. A file present in the repository is not proof that its SQL has been applied.

- Preserve existing schema semantics, identifiers and data unless a schema change is reviewed and approved.
- Include the ordered SQL script and its migration documentation in the relevant pull request. Record supported starting schema, dependencies, purpose, data effects, verification procedure and recovery or rollback steps.
- Preserve reviewed migration versions and record which versions have been applied to each environment. Use a subsequent version for approved corrections after a migration has been released.
- Validate migrations against an isolated database copy. Obtain approval before applying changes to shared test or production databases.
- Coordinate script execution through the approved database release process. The migration tracking mechanism and production execution workflow remain pending.

Continue explicit SQL development while evaluating Dapper and EF Core against a representative legacy module, as approved in Section 3. Adoption of another persistence or migration framework remains subject to technical review.

### 7.4 Database environments

| Environment | Role |
| --- | --- |
| Isolated local/development database | Experimental schema work and migration validation using an approved database copy. Availability and provisioning remain pending. |
| SQL Server ending in `.100` | Shared test and coordinated integration testing. |
| SQL Server ending in `.200` | Current OLD AMS production database. |
| Final NEW AMS production database | Pending infrastructure and cutover decision. |

Use isolated databases for experimental changes. Shared test changes require coordination and approval. Production schema or data changes follow the approved release and cutover process. See [deployment and environments](05-deployment.md) for environment configuration.

### 7.5 Data ownership by business module

Business modules own the application services and rules for maintaining their respective data. Database operations reside in Infrastructure behind the owner’s application contracts. Other modules consume those contracts for shared capabilities and coordinate cross-module workflows through the approved service patterns.

| Data or capability | Logical owner |
| --- | --- |
| Account identity and authentication-related operations | Identity |
| Role and group membership, user and group principal restrictions | Access Administration |
| Crew records and contracts | Crewing |
| Applicant records and recruitment approvals | Recruitment |
| Training schedule and booking records | Training |
| Planning workflows, planned crew movements and assignment letters | Planning, coordinated with Crewing for crew assignment and contract data |
| Fleet, principal, vessel, rank, port and flag state reference data | Fleet Management |
| Allotment records | Allotment |
| Activity records | Activities |
| Reports and exports | Reports consumes data through owning modules and applicable access policies |
| Operational corrections | Administration invokes the services of the owner of the affected records |

These are logical application ownership boundaries. Verify specific tables, shared records and write responsibilities against the legacy schema and confirmed workflows. Use the owner’s interfaces for changes affecting data owned by another module.

### 7.6 Database documentation

Maintain the [database documentation index](../database/README.md) under `docs/database/`.

| Folder | Content |
| --- | --- |
| [`schema/`](../database/schema/README.md) | Verified schema baseline and inventory of database objects |
| [`diagrams/`](../database/diagrams/README.md) | Logical relationship diagrams and verified physical ERDs |
| [`migrations/`](../database/migrations/README.md) | Versioned migration documentation, prerequisites, validation and recovery |
| [`data-dictionary/`](../database/data-dictionary/README.md) | Field definitions, SQL types, nullability and business meaning |

Update the database documentation and relevant module guides when a schema, data meaning or ownership decision changes. Clearly distinguish evidence from source code, declared DDL and live schema verification.

### 7.7 Production cutover

NEW AMS will enter operational use through a complete system cutover. The final production database strategy remains open: reuse the existing production database after retiring OLD AMS, migrate data to a separate database, or restore a verified production backup into the final environment. Evaluate compatibility, migration duration, data integrity, recovery and operational ownership before choosing the final approach. Establish cutover acceptance criteria, data reconciliation and rollback procedures before release.

See [project database and migration instructions](../../README.md#5-database-and-migrations) for the current repository workflow.
