# Crew profile schema review

[Profile requirements](../../crewing/crew-profile.md) · [Read-only comparison](verify-crew-profile.sql)

**Verified on the shared .100 test database** on 2026-12-23 UTC using SQL Server 12.0.4100.1, compatibility level 120, with database VIEW DEFINITION permission. The [comparison](verify-crew-profile.sql) uses the OLD AMS EF6 Target storage model from `CrewMigration/202604071416543_CrewchangeView-Update.resx` in the 2026-11-19 source snapshot.

All 22 tables and 278 expected columns were present. SQL types and primary key membership matched. All 43 modeled foreign keys matched and were enabled and trusted. The eight differences below are expected when rerunning against this test baseline. No production comparison or row-level checks were performed.

| Test database object | Difference from migration model |
| --- | --- |
| People.Selected, Planned, Inactive, EmailVerified, RegistrationApproved | Five non-nullable bit columns, each defaulting to 0. EF storage metadata marked them nullable. |
| CrewEmployHists.Applicant_ApplicantID | Additional nullable int with no declared foreign key |
| Vessels.PortOfregistry | Additional nullable nvarchar(max) |
| Vessels.PortsList_PortID | Additional nullable int referencing dbo.PortsLists.PortID through an enabled, trusted foreign key |

Additional catalog checks confirmed People.ID is an identity column. People, PhotoFiles, CrewAssignments and CrewContracts have no unique indexes beyond their primary keys and no table triggers. PhotoFiles.PersonID, both CrewID links and CrewContracts.CrewAssignmentID have non-unique indexes. Neither a unique AMS number nor a single photo per person is enforced by these indexes.

## Read path

- Resolve access to `People.ID` before exposing profile fields. Keep `CrewNumber` (AMS number), `SRNnumber` and `SeaCrewNumber` as separate strings. No uniqueness assumption for these numbers.
- Left join the four nullable reference IDs to Ranks, Fleets, Principals and Vessels for their name and code. Missing placement data must not silently remove an otherwise authorized row. The existing [list reader](../../../AviorCrewMgt.Infrastructure/Crewing/CrewListReader.cs) excludes missing fleet IDs for ordinary readers.
- Use EmploymentStatus for inactive access, independently of Inactive, CrewStatus and AviorStatus. Compute age from nullable Bday. Availability is a nullable date. Selected and Planned are separate non-nullable bits on the test database.
- Fetch photos separately by authorized PersonID and FileType (Picture = 1 in OLD AMS Models/FileType.cs). FileId is the key. The model does not establish one picture per person. Verify selection for duplicates before display.
- Fetch child collections independently by CrewID. For principal scope, require matching CrewAssignmentID **and** CrewID between contract and assignment. Separate foreign keys do not enforce common ownership. Preserve the list reader's event ordering. Never infer a displayed current vessel from a historical grant.

## Storage relationships

The table lists outgoing references. A question mark marks a nullable source column. The [comparison script](verify-crew-profile.sql) contains the column definitions and target keys.

| dbo table | Primary key | Source column → referenced table |
| --- | --- | --- |
| People | ID | RankID? → Ranks, FleetID? → Fleets, PrincipalID? → Principals, VesselID? → Vessels |
| AviorHists | AviorHistID | CrewID? → People |
| CrewAssignments | CrewAssignmentID | CrewID? → People, RankID? → Ranks, VesselID? → Vessels, PrincipalID? → Principals, FleetID? → Fleets |
| Fleets | FleetID | — |
| Principals | PrincipalID | FleetID? → Fleets |
| DocCategories | DocCategoryID | — |
| CrewDocs | CrewDocID | DocCategoryID? → DocCategories, DocTypeID? → DocTypes, CrewID? → People |
| DocTypes | DocTypeID | DocCategoryID? → DocCategories |
| DocuFiles | DocuFileId | CrewDocID → CrewDocs |
| Vessels | VesselID | VesselCategoryID? → VesselCategories, VesselTypeID? → VesselTypes, FlagID? → VesselFlags, OwnerID? → VesselOwners, CbaID? → VesselCBAs, FleetID? → Fleets, RegistryPortID? → RegistryPorts, SalaryTypeID? → SalaryTypes, FlagStateReqID? → FlagStateRequirements, Principal_PrincipalID? → Principals |
| Ranks | RankID | RankClassID? → RankClasses |
| CrewBackgrounds | CrewBackgroundID | CrewID? → People |
| CrewContracts | CrewContractID | RankID? → Ranks, FleetID? → Fleets, PrincipalID? → Principals, VesselID? → Vessels, CrewID? → People, CrewAssignmentID? → CrewAssignments |
| ContractFiles | ContractFileId | CrewContractID → CrewContracts |
| CrewEmployHists | CrewHistID | CrewID? → People |
| CrewPayrolls | CrewPayID | CrewID? → People |
| CrewRemarks | CrewRemarkID | CrewID → People |
| PhotoFiles | FileId | PersonID → People |
| CrewMedHists | CrewMedHistID | CrewID? → People |
| MedDocFiles | MedDocFileId | CrewMedHistID → CrewMedHists |
| CrewPerfHists | CrewPerfHistID | CrewID? → People |
| PerfDocFiles | PerfDocFileId | CrewPerfHistID → CrewPerfHists |

## Live verification criteria

Run the comparison on the approved shared test database with catalog visibility. Record engine version, compatibility, UTC capture time and metadata visibility. Review every difference, including additional columns and disabled or untrusted references. Missing metadata may reflect permissions. An empty difference set only covers the compared types, nullability, primary key membership and foreign key mappings. It does not establish unique indexes, defaults, triggers, data quality, or production parity. No application rows are selected.
