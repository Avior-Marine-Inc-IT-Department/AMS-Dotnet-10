# Schema baseline and inventory

[Database documentation](../README.md)

**Baseline status** — Crew profile tables verified on the shared test database. The wider inventory below is derived from SQL referenced by NEW AMS source code.

The [Beneficiary/Allotment review](beneficiary-allotment.md) covers both the crew and payroll catalogs, with [read-only verification SQL](verify-beneficiary-allotment.sql).

## Known SQL objects

The [Personal Details edit review](personal-details-edit.md) extends the profile comparison with concurrency, edit dependencies, duplicate identifiers and relationship checks.

The [crew profile schema review](crew-profile.md) records the verified mappings and eight differences from the OLD AMS migration snapshot.

| Object | Logical data area | Current application use |
| --- | --- | --- |
| `dbo.AspNetUsers` | Identity | Account identity and legacy password hash lookup |
| `dbo.AspNetRoles` | Access Administration | Role directory and role names |
| `dbo.AspNetUserRoles` | Access Administration | User-role membership links |
| `dbo.AspNetUserClaims` | Access Administration | Individual principal boundaries and direct-role provenance |
| `dbo.Groups` | Access Administration | Group directory, including SuperAdmin and Operations fleet groups |
| `dbo.ApplicationUserGroups` | Access Administration | User-group membership links |
| `dbo.ApplicationRoleGroups` | Access Administration | Role-group membership links |
| `dbo.People` | Crewing | Crew list, employment state and current fleet/principal data |
| `dbo.CrewContracts` | Crewing | Contract history and effective principal lookup |
| `dbo.CrewAssignments` | Crewing and Planning | Assignment and sign-on/sign-off events used by principal lookup |
| `dbo.Fleets` | Fleet Management | Fleet identifiers and codes |
| `dbo.Principals` | Fleet Management | Principal directory and fleet association |
| `dbo.AviorCrewGroupPrincipalScope` | NEW AMS Access Administration extension | Group principal selection data; declared in a repository SQL script |

Sources: [crew list SQL](../../../AviorCrewMgt.Infrastructure/Crewing/CrewListReader.cs), [account reader](../../../AviorCrewMgt.Infrastructure/Identity/LegacyAccountReader.cs), [fleet reader](../../../AviorCrewMgt.Infrastructure/Identity/OperationsFleetReader.cs), [access directory reader](../../../AviorCrewMgt.Infrastructure/Administration/AccessDirectoryReader.cs), [membership writer](../../../AviorCrewMgt.Infrastructure/Administration/MembershipWriter.cs) and [group-scope DDL](../../../AviorCrewMgt.Infrastructure/Administration/CreateGroupPrincipalScope.sql).

## Baseline capture requirements

Once an approved database is available for metadata verification, capture:

- Source environment, capture date, SQL Server version and database compatibility level.
- Schemas, tables and column definitions, including SQL types, nullability, defaults and computed columns.
- Primary keys, unique and foreign keys, check constraints, indexes and relationships.
- Views, procedures, functions and triggers, including relevant dependencies and definitions.
- Comparison of test and production schema metadata and reconciliation of any differences before establishing the authoritative baseline.

Record metadata only. Review the baseline and associate it with the applicable source and schema version. Add module-specific schema references as the remaining OLD AMS features are migrated.

## Verification limitations

Current SQL references establish a partial inventory, not a complete database definition. Actual column types, keys, indexes, constraints, stored procedures, views, triggers, functions, and discrepancies between environments are pending verification. Installation of the application-owned group scope table must be confirmed separately for each environment.
