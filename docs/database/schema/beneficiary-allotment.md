# Beneficiary and allotment schema verification

[Legacy behavior](../../crewing/beneficiary-allotment-audit.md) · [Reproducible SELECT checks](verify-beneficiary-allotment.sql)

Verified 2026-12-28 (server date) on .100, SQL Server 12.0.4100.1, crew database compatibility 120, VIEW DEFINITION available. The runner checked the .100 data source, required encryption and the configured server certificate, and disabled blanket certificate trust. SqlClient reported TLS 1.0. These checks used metadata and aggregates only. No bank details, names, birth dates, audit payloads or individual identifiers were returned.

Run the script from AviorCrewDataBase with read and metadata access to both test catalogs. The script uses three-part names for AviorPayrollDataBase. It does not select a server or enforce the runner's host check. Counts are a test snapshot, not production totals. The statements run separately, without a shared snapshot transaction.

## Profile storage in AviorCrewDataBase

| Table | Key and ownership | Stored fields |
|---|---|---|
| CrewBackgrounds | CrewBackgroundID int identity PK, nullable CrewID → People.ID | BenLasttName (exact spelling), BenFirstName, BenMiddleName, Relationship, Address, ContactNumber, BenSex, ContactPerson, ContactRelationship, ContactAddress, ContactMobile are nullable nvarchar(max). BenBday is nullable date. BenAge int and ForOwwa, ForPhilHealth bit are required. |
| CrewPayrolls | CrewPayID int identity PK, nullable CrewID → People.ID | AllotNumber int required. AllotName, CrewRelationship, AllotAddress, ContactNo, BankName, AllotType nullable nvarchar(max). AccountNo nullable nvarchar(14). Amount, RegularAllotment, ExtraAllotment, EmergencyAllotment and TotalAllotment required decimal(18,2). |
| Relationships | RelationshipId PK | Relation and Remarks nullable. 24 rows, 24 distinct labels. No FK to either profile table. |

Both profile tables have a nonunique CrewID index. Each owner can have zero or many rows independently. Only the primary keys are unique. There is no association between individual beneficiary and payout rows, no contract or period key on either, and no separate contact key. Join each collection independently through authorized People.ID. Joining both by CrewID in one flat result multiplies rows and inflates totals.

### Measured profile data

| Check | Result |
|---|---|
| Beneficiary records | 8,799 across 3,700 owners. All resolve to People. 2,688 owners have multiple rows, maximum 12. |
| Birth data | 1,851 missing dates, 11 future dates. 6,659 stored ages differ from the SQL anniversary calculation among dated rows. These counts can overlap. |
| Other details | 2,248 nonblank contact names, 6,484 nonblank sex values. |
| Eligibility flags | 6,427 OWWA and 6,223 PhilHealth rows. 2,009 and 1,936 owners respectively have multiple flagged rows. |
| Instructions | 6,356 across 3,591 owners. All resolve to People. 2,360 owners have multiple rows, 399 have exactly three, three have four. 2,359 owners repeat an AllotNumber. |
| Relationship text | 1,331 instructions lack a matching lookup label, including missing values. Preserve stored text. |
| Account data | 6,340 nonblank, 16 null. 130 exceed the 12 boxes used by the indexed PDF fields. Preserve as text. |
| Amounts | 3,795 nonzero Amount values. 3,532 differ from regular + extra + emergency. 234 rows have all four component/special fields zero, one of these has nonzero Amount. |
| Special allowance | Six special labels, five positive TotalAllotment values. None of those five coexist with ordinary amounts or fall outside current FLEETC. |
| Active people with fleet | 1,833 total, 1,738 with beneficiaries, 1,741 with instructions, 1,711 with both. This population filter does not apply an individual user's authorization. |

### Older crew-database period tables

Allotments and TempAllotments reference People, Principals, Vessels and CrewContracts. RankID lacks a corresponding FK. Allotees, SocialCosts and Deductions each reference the parent allotment and People. Temp equivalents follow the same pattern. All eight tables were empty. Across these eight and the three profile tables the 22 inspected FKs were enabled and trusted with NO_ACTION on delete. No table triggers were found on these eleven tables.

## Separate AviorPayrollDataBase

The 11 inspected payroll foreign keys were enabled and trusted with NO_ACTION on delete. Payroll has **recipient-level** deductions and costs. Its names and relationships differ from those in the crew catalog.

| Parent → child | Verified link |
|---|---|
| TempPayrollPeriods → CrewTempAllotments | TempPayrollPeriodID |
| PayrollPeriods → CrewTempAllotments and CrewAllotments | PayrollPeriodID |
| CrewTempAllotments → CrewTempAllotees | TempAllotmentID |
| CrewTempAllotees → CrewTempSocialCosts and CrewTempDeductions | TempAlloteeID |
| CrewAllotments → CrewAllotees | AllotmentID |
| CrewAllotees → CrewSocialCosts and CrewDeductions | AlloteeID |
| DeductionTypes → both deduction tables | DeductId |

PayrollPeriods.TempPayrollPeriodID is a logical link without an inspected FK. All 25 payroll periods resolved to a temporary period out of 26 temporary periods. CrewTempAllotments has an identity TempAllotmentID and nullable CrewID, TempPayrollPeriodID and PayrollPeriodID. Both period IDs have nonunique indexes. Cross-catalog crew and contract ownership requires explicit checks. No direct CrewPayID link identifies the originating profile instruction.

| Test snapshot | Findings |
|---|---|
| CrewTempAllotments | 26,959 rows for 2,289 distinct crew IDs, all resolve to People. Every row has a temporary period. 98 crew/period pairs repeat, maximum 16 rows. 47 rows lack recipients. |
| Completed periods | 26,050 rows belong to completed temporary periods and 26,050 carry a payroll period ID. No completed rows lack a final period, and no linked period IDs disagree with the temporary period mapping. 25,028 completed rows are marked sent. This flag does not prove delivery. |
| CrewContractID | All populated. 458 references have no matching contract, three match a different owner. None of the matched contracts have null owners. |
| CrewTempAllotees | 53,885 rows, all parents resolved and crew IDs agreed. |
| CrewTempSocialCosts | 80,556 rows. All parents resolved. 12 child crew IDs resolve to a different person from the recipient. |
| CrewTempDeductions | 6,284 rows, all parents resolved and crew IDs agreed. |
| Other tables | CrewAllotments, CrewAllotees, CrewSocialCosts, CrewDeductions and PayrollEntryHistories empty. Four AllotmentMissingCrews rows. |

The mismatches establish differences between test records. They do not establish why the differences arose, whether the databases were restored together, or whether any payment was wrong. Do not infer a replacement contract from the latest assignment. An unresolved or conflicting link cannot authorize access to the linked person's details or files.
