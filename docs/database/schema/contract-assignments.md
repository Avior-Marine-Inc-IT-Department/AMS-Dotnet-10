# Contract/Assignments schema verification

[OLD AMS workflow audit](../../crewing/contract-assignments-audit.md) · [Read-only SQL](verify-contract-assignments.sql) · [Crew profile baseline](crew-profile.md)

Verified on 2026-12-28 against the .100 test database using the existing local connection with mandatory encryption, a pinned server certificate and TrustServerCertificate disabled. SQL Server returned version 12.0.4100.1, compatibility level 120 and VIEW DEFINITION permission. The server negotiated TLS 1.0. No connection settings were changed.

Run the linked SELECT batch only after checking the target. It returns metadata and aggregate counts. DATALENGTH checks for content without returning bytes. No personal records, filenames, wage amounts or attachments are returned. Each statement observes the test data at execution time. These counts describe the test snapshot, not production or permanent invariants.

## Verified keys and dependencies

The catalog returned **22 tables, 377 columns and 56 outgoing foreign keys**, plus 17 incoming references from other tables. All 73 constraints were enabled and trusted. The 22 primary keys are integer identities. The other 56 indexes are nonunique. No table triggers were found. The SQL reports type, byte length, precision, scale, nullability, identity, key order, targets and delete actions.

A question mark denotes a nullable FK. Cascade describes what happens when the parent is deleted. All other listed links use NO ACTION.

| Table | Primary key | Outgoing foreign keys |
|---|---|---|
| CrewAssignments | CrewAssignmentID | CrewID? → People.ID, PrincipalID? → Principals.PrincipalID, RankID? → Ranks.RankID, VesselID? → Vessels.VesselID, FleetID? → Fleets.FleetID |
| CrewContracts | CrewContractID | CrewID? → People.ID, PrincipalID? → Principals.PrincipalID, RankID? → Ranks.RankID, VesselID? → Vessels.VesselID, CrewAssignmentID? → CrewAssignments.CrewAssignmentID, FleetID? → Fleets.FleetID |
| ContractFiles | ContractFileId | CrewContractID → CrewContracts.CrewContractID (cascade) |
| CrewReplacements | ReplacementID | PrincipalID? → Principals.PrincipalID, VesselID? → Vessels.VesselID, CrewChangeID? → CrewChanges.CrewChangeID, CrewAssignmentID? → CrewAssignments.CrewAssignmentID |
| CrewChanges | CrewChangeID | PrincipalID? → Principals.PrincipalID, PortID? → PortsLists.PortID, VesselID? → Vessels.VesselID, FleetID? → Fleets.FleetID |
| AviorHists | AviorHistID | CrewID? → People.ID |
| Allotments | AllotmentID | CrewID? → People.ID, PrincipalID? → Principals.PrincipalID, VesselID? → Vessels.VesselID, CrewContractID? → CrewContracts.CrewContractID |
| TempAllotments | TempAllotmentID | CrewID? → People.ID, PrincipalID? → Principals.PrincipalID, VesselID? → Vessels.VesselID, CrewContractID? → CrewContracts.CrewContractID |
| PnIModels | PnIID | CrewID → People.ID (cascade), PrincipalID → Principals.PrincipalID (cascade), RankID → Ranks.RankID (cascade), PortID → PortsLists.PortID (cascade), VesselID → Vessels.VesselID (cascade), CrewContractID → CrewContracts.CrewContractID (cascade) |
| BasicWages | BasicWageId | RankId → Ranks.RankID (cascade), SalaryTypeID → SalaryTypes.SalaryTypeID (cascade) |
| SalaryTypes | SalaryTypeID | PrincipalID? → Principals.PrincipalID |
| CrewSeaServices | SeaServiceID | CrewID → People.ID (cascade) |
| CrewBackgrounds | CrewBackgroundID | CrewID? → People.ID |
| CrewPayrolls | CrewPayID | CrewID? → People.ID |
| VesselCBAs | CbaID | — |
| Allowances | AllowanceId | RankId → Ranks.RankID (cascade), SalaryTypeID → SalaryTypes.SalaryTypeID (cascade) |
| Bonus | BonusId | RankId → Ranks.RankID (cascade), SalaryTypeID → SalaryTypes.SalaryTypeID (cascade) |
| Extras | ExtraId | RankId → Ranks.RankID (cascade), SalaryTypeID → SalaryTypes.SalaryTypeID (cascade) |
| Seniorities | SeniorityId | PrincipalID? → Principals.PrincipalID, RankId → Ranks.RankID (cascade), SalaryTypeID → SalaryTypes.SalaryTypeID (cascade) |
| PrincipalBonusSteps | PrincipalBonusStepId | PrincipalID? → Principals.PrincipalID, RankId → Ranks.RankID (cascade), SalaryTypeID → SalaryTypes.SalaryTypeID (cascade) |
| RejoiningBonusSteps | RejoiningBonusStepId | PrincipalID? → Principals.PrincipalID, RankId → Ranks.RankID (cascade), SalaryTypeID → SalaryTypes.SalaryTypeID (cascade) |
| PortsLists | PortID | — |

### Core fields

The 37 columns on the three core tables agree with the earlier [EF6 profile inventory](verify-crew-profile.sql). Both assignment and contract have their own nullable crew, fleet, principal, vessel and rank IDs. These are independent references. No composite constraint enforces common ownership, consistent placement or a single contract per assignment.

- **CrewAssignments** stores nullable dates DepDate, SignOnDate, SignOffDate and ArvlDate, required int DepTravelTime, SeaTime and ArrTravelTime, required bit DepConfirm, ArrConfirm and WithContract, and nullable nvarchar(max) AviorStatus.
- **CrewContracts** stores required int ContractNo and ContractDuration, nullable dates DateSigned, StartofContract and EndofContract, nullable nvarchar(max) Status and Remarks and an optional assignment reference. Use CrewContractID as the key. Every sampled ContractNo was zero.
- **ContractFiles** stores required int FileType, nullable FileName nvarchar(255), ContentType nvarchar(100) and Content varbinary(max). Each file requires a contract. The parent index allows multiple files. Crew document files in DocuFiles are unrelated.

The final SQL statement separately checks two training schedules affected by Planning cancellation. PDOSWeeklies and EAntiPiracyWeeklies both have nullable CrewID references to People.ID. Neither schedule links directly to a specific assignment or contract. They are outside the 22-table inventory above.

### Links that require special care

- AviorHists.CrewAssignmentID is a required int **without a foreign key**. Multiple OLD AMS workflows store CrewContractID here. Other workflows write CrewAssignmentID. Never resolve it by number alone. Filter history by CrewID first and keep ambiguous records independent.
- CrewReplacements.CrewAssignmentID points to the incoming assignment. SignOffAssignID, SignOffCrewID, SignOnCrewID, both rank IDs and FleetID are not enforced by FKs on that table. Validate both participants independently. CrewChangeDocFiles references CrewChanges separately.
- CrewBackgrounds and CrewPayrolls provide beneficiary and allotment details for contract preparation. Allotments and TempAllotments are separate contract-linked tables. Each has dependent allotee, deduction and social cost rows. Their contract references can block deletion.
- Contract deletion cascades to ContractFiles and PnIModels. PnIModels deletion also cascades to PnILegals, PnIClaims, PnIEmails, MedicalRecords, PnICosts, PnIDiagnoses and PnIFiles. No deletion was executed to test these catalog-defined effects.
- Vessels references SalaryTypes, VesselCBAs and PortsLists. Generation depends on rank and salary settings. The table relationships do not establish permission to expose payroll, medical or beneficiary information.

## Test database observations

| Check | Result | Consequence |
|---|---|---|
| Ownership | 25,185 assignments and 25,184 contracts across the same 4,298 owners. No missing owners. 25,055 linked contracts, all with matching owners. | Require both CrewAssignmentID and CrewID on every join. |
| Missing and repeated links | 129 unlinked contracts, all marked NO CONTRACT. 132 assignments have no same-owner contract. Two assignments have multiple contracts. | Preserve placeholders and unmatched assignments. Avoid SingleOrDefault and implicit repairs. |
| Independently highest IDs | 11 highest-ID contracts lack an assignment link. The remaining highest-ID contracts point to the highest assignment for their owner. | An apparent match today does not establish a rule for relinking. |
| Event ordering | 3,929 owners have a dated matched pair. For 11 the latest event selects a different contract from the highest ID. | Preserve the existing authorization event order independently of UI order. |
| Placement conflicts | Among matched pairs, 1 principal, 2 vessels, 2 fleets and 0 ranks disagree when both values exist. | Preserve the source of each value. Counts can overlap. |
| Date conflicts | 1,456 starts differ from sign-on and 1,526 ends differ from sign-off where both are present. 139 contracts end before they start. | Keep contract and movement dates separate. |
| Assignment chronology | 3 departures after sign-on, 143 sign-ons after sign-off, 34 arrivals before sign-off. 58 arrivals confirmed without departure confirmation. | Show recorded dates and flags without inferring a valid sequence. |
| Confirmation | 7,662 sign-off dates without arrival confirmation. No confirmed departure missing sign-on or confirmed arrival missing arrival date. | A sign-off date may be a projection. |
| Contract state | 4,342 NO CONTRACT rows, 4,377 without vessel, 7,599 nonpositive durations and 211 FINISHED CONTRACT rows without an end. | The legacy Admin vessel filter hides records. Missing information needs explicit display rules. |
| Attachments | 20,582 files, all populated and FileType 3. 20,415 declared PDF, 167 with other or missing labels. Three contracts have multiple files. 4,605 have no file row. | MIME labels and FileType do not verify content. Validate before inline display. |
| Signed dates and flags | 2,288 contracts have content without DateSigned, none have a signed date without content. 16 assignments are flagged without content and 65 have content with the flag off. | Derive attachment availability from populated files on same-owner contracts, independently of signature and status. |
| History | Of 21,132 rows, 19,885 match only a same-owner contract, 9 only a same-owner assignment, 15 both, 1,223 neither. 1,210 keys are zero. | A naive assignment join hits a different person for 12,817 rows. Even a same-owner number match cannot prove intent. |
| Planning | 16,788 replacements. Seven non-null outgoing assignment IDs have no corresponding row. No unequal comparable incoming or outgoing crew IDs. | Handle absent references without discarding the remaining assignment. |
| Downstream data | 318 P&I rows link to contracts with matching owners. Both allotment tables were empty. | Allotment relationships were verified by metadata only. |

## Read-only verification cases

Test a person with no rows, placeholders, historical placements, multiple contracts on one assignment, conflicting owners, stale flags, multiple files, absent content, reversed dates and both interpretations of the history key. Confirm that joining files cannot multiply contract counts. Verify access independently for each historical record and attachment once the business permissions are defined. Recheck the database after browsing to confirm no changes to placement, links, dates, flags, history or planning.
