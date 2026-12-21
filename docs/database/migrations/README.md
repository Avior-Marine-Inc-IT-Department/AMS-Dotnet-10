# Database migration register and standards

[Database documentation](../README.md) · [Data architecture](../../architecture/03-data-architecture.md#73-versioned-sql-migrations)

**Status:** Versioned SQL migration convention approved. The existing application-owned script is cataloged below. Environment application history is pending verification.

## Current migration register

| Script | Purpose | Repository location | Application status |
| --- | --- | --- | --- |
| `CreateGroupPrincipalScope.sql` | Create the application-owned group principal boundary table | [Existing Administration SQL script](../../../AviorCrewMgt.Infrastructure/Administration/CreateGroupPrincipalScope.sql) | Verify separately in each environment |

The existing script declares `dbo.AviorCrewGroupPrincipalScope`, with `GroupId int NOT NULL` as the primary key and a cascading foreign key to `dbo.Groups(Id)`, and `PrincipalIds nvarchar(max) NOT NULL` for the selected principal ID list. Installation depends on the compatible legacy `Groups` table. Confirm whether the table is already installed, verify its definition against the script and test the group scope behavior before relying on it. Any recovery involving removal of the extension must account for stored selections and obtain approval.

## Versioned migration convention

New SQL migration scripts belong in `AviorCrewMgt.Infrastructure/Database/Migrations/`, using unique ascending version numbers and descriptive names. The current unversioned script must be reconciled with the environment history before it is moved or assigned a version in the central collection. No migration runner is currently established in the repository.

## Migration record requirements

Record the following for each new version:

| Field | Required information |
| --- | --- |
| Version and script | Version identifier and link to reviewed SQL file |
| Purpose | Business or technical reason and owning module |
| Prerequisites | Starting schema, dependencies and permitted environment |
| Changes | Tables, columns, records, constraints and dependencies affected |
| Order | Required earlier scripts and release sequence |
| Validation | Isolated-database checks and expected results |
| Recovery | Recovery or rollback procedure and effect on existing data |
| Review | Reviewed change reference and approval for shared environment execution |
| Execution | Environment, version, result and execution date; maintain actual execution history separately from the intended migration list |

## Deployment principles

Validate SQL on an isolated copy before applying to shared test or production databases. Preserve legacy compatibility and obtain approval for shared-environment changes. Do not automatically apply a script from application startup unless an approved migration mechanism explicitly supports that behavior. Production execution and version-tracking mechanisms are pending.
