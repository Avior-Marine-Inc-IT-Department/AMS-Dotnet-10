# OLD AMS Contract/Assignments audit

[Crewing](README.md) · [Verified schema and aggregate findings](../database/schema/contract-assignments.md) · [Read-only verification SQL](../database/schema/verify-contract-assignments.sql) · [Crew scope](../authorization/crew-scope.md)

Reviewed 2026-12-28 against the 2026-11-19 OLD AMS snapshot and the .100 test database. This is a static trace of active MVC paths with read-only SQL checks. No legacy actions, jobs, file downloads, signing, printing or mutations were executed. Line references below are relative to that snapshot's Controllers directory. The combined profile tab now supports read-only access. Confirmed permissions and outstanding decisions are recorded separately below.

## Read-only backend

The [Application service](../../AviorCrewMgt.Application/Crewing/CrewContractService.cs) and [SQL reader](../../AviorCrewMgt.Infrastructure/Crewing/CrewContractReader.cs) are registered in Web. GET /Crew/Profile/{id}?contracts=true renders only the current period. GET /Crew/Profile/{id}?history=true renders all remaining records together in Crew History. Contracts appear under their linked assignments. Unmatched contracts appear separately. GET /Crew/ContractAttachment/{id} takes contractId and fileId, with download=true for downloads. Inaccessible files return 404. All mutations remain pending.

- GetForUserAsync resolves the authenticated user's crew scope for each call. Denied or missing people return null. An authorized person can have two empty lists. Assignments and contracts are returned separately in descending ID order. This order does not establish which period is active. Pair records by assignment ID and crew ID only. Retain unmatched records, multiple contracts, separate placement and movement dates, stored durations, and NO CONTRACT placeholders.
- A file requires matching owner and assignment link, and both period records must match the person's current fleet and effective principal. This conservative interpretation applies even to global readers. For ON-BOARD and ASSIGNED the principal comes from People. Otherwise use the latest dated same-owner contract event, consistently with the crew list. Missing or conflicting boundaries and placeholders withhold files. An empty file list does not prove absence of a signed contract.
- ReadFileForUserAsync rechecks scope and the requested crew, contract and file identifiers. Preview and download share the policy. Consume the authorized stream inside the callback. The list contains only metadata for populated, accessible files, including legacy multiples. The shared Web response handler validates file signatures before preview. The stored MIME label and WithContract flag are not proof of content.
- This reader does not infer signed compensation from current salary schedules or use the ambiguous AviorHists key. Pay details and contract generation require separate handling.
- [Application tests](../../tests/AviorCrewMgt.Tests/CrewContractTests.cs) cover role, fleet and principal changes, inactive crew, placeholders and direct file mismatches. Synthetic LocalDB checks covered unmatched rows, multiple files and streaming. Live .100 checks used metadata only.

## Confirmed Contract/Assignments permissions

These permissions apply within authorized crew scope. Query includes Training and other recognized query readers. Only the read permissions are implemented. It does not grant new application permissions.

| Permission | Query | Admin | Operations |
|---|---|---|---|
| View current and historical assignment and contract details | Yes | Yes | Yes |
| View wage and salary details, including allowances, bonuses and overtime | Yes | Yes | Yes |
| View and download current attachments within scope | Yes | Yes | Yes |
| View and download historical attachments within the historical fleet and principal boundary | Yes | Yes | Yes |
| Generate and print contracts and associated processing forms | No | Yes | Yes |
| Edit wages during generation | No | Yes | No |
| Perform fleet planning and operational crew movements | No | No | Yes |
| Manually correct current and historical assignments and contracts | No | Yes | No |
| Correct departure, sign-on and sign-off dates | No | Yes | No |
| Correct arrival date | No (view-only rule) | Yes | No |
| Correct contract signing date and remarks | No | Yes | No |
| Correct duration inputs, with automatic recalculation | No | Yes | No |
| Delete assignment, contract or historical records | No | Yes | No |
| Upload a signed PDF to a current contract | No | No | Yes |
| Upload a signed PDF to a historical contract | No | Yes | No |
| Delete an attachment from a current or historical contract | No | Yes | No |
| Replace an attachment directly | No | No | No |
| View Contract/Assignments audit records | No | Yes | No |

The arrival-date response for Query was unspecified. The confirmed view-only rule denies manual corrections. Admin corrections do not confer planning authority. Operations may execute Planning workflows but cannot directly overwrite existing records. Wage editing during generation does not grant permission to maintain wage tables.

### Record visibility and history

The display uses assignment status ASSIGNED or ON-BOARD, taking the highest assignment ID among candidates. The .100 check found one active person with three candidates and all 995 ON-BOARD assignment rows with sign-off dates. People status can disagree with assignment status. A projected sign-off date or a stale contract status alone cannot determine current service. The current assignment takes the highest-ID linked contract that is not FINISHED CONTRACT, preferring a real contract over a NO CONTRACT placeholder. Without a qualifying assignment the current tab is empty. All remaining rows appear once in history, including unmatched contracts. This is a display rule only. It does not update records or change attachment authorization.

- Show only the current assignment and its contract under Contract/Assignments. Group all remaining records in Crew History by same-owner assignment link. Include records from earlier fleets and principals. Keep active assignments and contracts out of Crew History. Never copy an active record to history as a side effect of a correction.
- A historical period from another fleet **or** principal remains visible as a record only. Withhold its attachment, including downloads, direct file URLs and any embedded copy. Apply the [shared attachment rule](../authorization/README.md#business-rules-and-workflows) only after establishing access to the file. A current crew grant alone does not authorize historical files. Do not infer access when period ownership cannot be verified.
- **NO CONTRACT** is a visible placeholder indicating that no substantive contract has been established for that period. OLD AMS seeds this status at crew creation and can also present it when no contract row exists. Distinguish a stored placeholder from an empty lookup. Never create a row during display. A missing PDF, unsigned date, zero duration or absent vessel alone does not establish NO CONTRACT. Retain a real contract with a missing file as a contract without an attachment.

### Date and duration rules

- Sign-on and contract start are independent. A sign-on correction must leave contract start unchanged.
- Follow OLD AMS by workflow. For a completed assignment, compute actual duration from the elapsed days between sign-on and actual sign-off, excluding travel days. Divide by 30 using integer division and discard the remainder. Do not add an inclusive day. For example, 59 days gives one month and 60 days gives two. See CrewAssignmentController:596–621 and PlanningController:1658–1696.
- For initial planning or upload with an agreed term, OLD AMS uses calendar months from sign-on to project the end. An extension uses its new start date and closes the preceding period one day earlier (CrewContractController:5239–5243 and PlanningController:3489–3556). Keep that projection separate from actual service. Manual corrections must not silently move projected sign-off or synchronize contract dates. Display stored values during read-only browsing.
- On changing actual sign-off, prompt Admin separately about changing contract end. Leave contract end untouched without explicit confirmation. Preserve the distinction between projected and actual sign-off.
- The active-period exclusion does not settle whether corrections to completed periods propagate to an existing history row. The legacy history key alone cannot identify that row safely.

### Attachment and deletion rules

One PDF per contract, maximum **4 MB**. OLD AMS displays that limit in Views/CrewContract/UploadContract.cshtml:16 and Views/Alert/NoContractUpload.cshtml:22. Its Web.config allows 1 GiB requests and the standard POST checks for positive length. The 4 MB figure is the user-facing contract limit. Enforce it on the server alongside PDF validation and a single-file check, including concurrent submissions.

Only Admin sees the attachment Delete button. Recheck authorization on the server. Removing an attachment must preserve the underlying assignment and contract. After deletion, Operations uploads the corrected current PDF. For a historical PDF, Admin performs both steps. No direct replacement. Do not automatically remove the extra files on the three legacy contracts with multiple attachments.

Only Admin can delete whole assignments, contracts and historical records. This is separate from clearing a flag, removing a file or cancelling a planned movement. The [verified cascades](../database/schema/contract-assignments.md#links-that-require-special-care) require explicit handling before enabling deletion. Permission to delete a contract does not authorize silent loss of linked P&I records.

### Audit requirements

Require a reason for every manual correction. Record who requested the correction and who performed it as distinct identities. Retain the prior and updated values, affected record, action and timestamp. Include the separate decision about changing contract end when applicable. Audit file uploads and deletions, including historical attachments. Restrict audit visibility to Admin for now, including API responses. These rules govern Contract/Assignments, independently of the Crew Documents activity label.

### Deferred Planning workflows

Define the detailed rules in Planning for assignment, sign-on, sign-off, extension, amendment, vessel transfer, rank promotion, replacement, sickness, repatriation, assignment cancellation, contract reversal and crew change completion. The legacy paths below describe observed behavior only.

## Findings that affect the combined tab

1. **Opening an assignment changes data in OLD AMS.** Both assignment actions can overwrite crew placement and link the independently selected highest-ID contract and assignment. On .100, 11 owners' highest-ID contracts lack that link. Rendering the new tab must not repair them.
2. **History has two different key meanings.** CrewAssignmentController:630 and PlanningController:1705 write a contract ID into AviorHists.CrewAssignmentID. CrewContractController:5739 writes an assignment ID. Joining that column to assignments without ownership checks would associate 12,817 history rows with a different person's assignment. Of 21,132 rows, only 24 even match a same-owner assignment. Neither link should authorize access.
3. **Removing a contract has several meanings.** Some legacy controls clear a flag, others roll back an assignment or delete records. Database cascades can delete contract files and P&I cases with their dependent records. Keep these operations separate.
4. **A contract file is distinct from a crew document.** The profile reads ContractFiles by contract, outside the 13 document categories. The existing Crew Documents permission matrix does not decide access to signed contracts, wages or historical files.

## Profile entry points and controls

| Legacy entry | Data selected | Visible behavior |
|---|---|---|
| Views/Query/ProfileView.cshtml:52–54 → QueryController.CrewContractViewPartial:1126 | Highest CrewAssignmentID and CrewContractID for CrewID, independently | Single contract summary. Creates an in-memory NO CONTRACT fallback and empty assignment if missing. Shows a file link when WithContract permits it. No separate assignment tab here. |
| Views/Crew/Edit.cshtml:137–153 → CrewAssignmentController.ViewCrewAssignment:57 or ViewCrewAssignmentAdmin:120 | Highest assignment and contract IDs for the person | Both render one assignment. The Admin role chooses the Admin partial. Both expose DeleteAssignment for ASSIGNED. Both save on display. |
| Views/Crew/Edit.cshtml:154–168 → CrewContractController.ContractProcessing:5553 | Highest assignment and contract IDs independently | One projected current or last contract. Upload, view and generation depend on placement, state and role. |
| Same view → ContractProcessingAdmin:5621 | All contracts for CrewID with non-null VesselID, descending CrewContractID | Multiple rows with view, upload, New Contract, Excel Contract and Remove Contract controls. The vessel filter excludes 4,377 test contracts, including placeholders. |
| CrewContractController.Viewcontracts:5436 and AviorSeaService:5464 | Contracts and assignments respectively | Different projections. The sea-service view uses assignment dates, SeaTime divided by 30 and the crew's rank. It is separate from CrewSeaServices and the contract register. |

**Assignment fields.** Rank code, vessel, principal code, departure, sign-on, departure confirmation, sign-off, arrival, arrival confirmation and Avior status. Fleet, travel intervals, sea time and WithContract also drive the workflows.

**Contract fields.** Rank code, vessel, principal code, date signed, start, end, duration in months, remarks, status and file controls. A zero duration can display as blank. ContractNo is a separate legacy field. It is zero on every .100 contract.

**Display rules.** The assignment actions label ON-VACATION as LAST ASSIGNMENT and clear the crew's principal and vessel. Otherwise they copy status and placement when both placement IDs are present or both are absent. Partial placement bypasses those branches. Regardless, the code then attempts to change the contract link and save. Missing latest rows can cause null dereferences.

ContractProcessing and the Query projection copy rank, principal, vessel and status from the latest placed assignment. Confirmed departure supplies sign-on as the displayed start. With both confirmations they also take sign-off as end, display FINISHED CONTRACT and label it LAST CONTRACT. A fallback compares a Where result to null, which does not test whether rows exist. These projections can disagree with stored contract values and with the linked assignment.

## Assignment lifecycle

| Stage and source | Observed rules and effects |
|---|---|
| CrewController:1636–1673 | Crew creation seeds an ON-VACATION assignment for EX-CREW or NOT ASSIGNED otherwise, plus a NO CONTRACT row. Placement can be incomplete. |
| CrewAssignmentController:183–227, CrewContractController:5506–5552 | Fleet filters vessels and principals. Rank class 1 uses PrincipalOfficerID. Classes 2 and 3 use PrincipalRatingID. Assignment lookup also includes class 4. |
| CrewAssignmentController.AddCrewAssignmentsPartial:275–430 | Requires rank, fleet, vessel, principal, departure and sign-on. The prior arrival check rejects when **both** dates precede it. Departure travel is sign-on minus departure. DepConfirm determines ON-BOARD versus ASSIGNED. Updates the person and adds an assignment and ASSIGNED contract. The new assignment ID is copied before the save. |
| PlanningController.AssignCrew:9011–9322 and SelectSignOnCrew:3021–3173 | Separate planning paths create or link expected changes and replacements. AssignCrew checks contact information for non-Admins and SeaCrewNumber for fleet 3. It compares sign-on with prior history when present and rejects more than four months ahead. Reliever selection updates crew placement and ASSIGNED state. |
| CrewAssignmentController.EditCrewAssignmentPost:446–657 | Binds movement dates, confirmations, owner and placement. Uses SingleOrDefault by assignment for the contract. A stored contract end can prefill sign-off. Confirming departure updates placement and ON-BOARD status. Arrival requires sign-off and arrival with sign-off no later than arrival. |
| Confirmed arrival, same action:599–643 | SeaTime is sign-off minus sign-on. Arrival travel is arrival minus sign-off. Sets ON-VACATION, clears person placement and availability, marks the contract FINISHED CONTRACT and writes AviorHists with integer sea days divided by 30. The history key receives CrewContractID. |
| EditCrewAssignmentAlertPost:709–896 and AdminController.EditCrewAssignmentPost:220–404 | Alternative validation and update paths. The alert editor checks departure before or on sign-on and sign-off before or on arrival. Both paths also use the contract ID for the history key. Do not assume identical validation or effects across editors. |
| CrewAssignmentController.SaveCrewAssignment:909 and DeleteAssignment:939–989 | Separate insert path. Deletion picks the first matching contract and replacement, may remove the last replacement's crew change, deletes the pair, clears placement and planning flags and restores status from the latest remaining assignment. Multiple saves and an absent predecessor can leave inconsistent results. |

## Signed contract, replacement and history workflows

- **Initial upload.** CrewContractController.UploadContract:5195–5279 clears DateSigned in the GET model. POST binds DateSigned, ContractDuration and Remarks. A populated upload and signed date cause replacement of the first PDF-type file, set WithContract, use assignment sign-on as contract start, add calendar months for end and set projected sign-off to that end. It clears Planned and Selected. The unsuccessful branch can change the flag in memory without saving. The older AddContract:5281–5434 inserts a contract separately.
- **Alternate upload.** AdminController.UploadContract:635–719 also accepts explicit start and end. It removes the first existing PDF before checking for replacement content, sets WithContract and can copy dates back to the assignment or calculate an end. The GET has an Admin attribute. Standard ContractProcessing exposes the alternate upload link for FleetF or Admin when the collection is non-null. A visible link and non-null collection do not guarantee action access or an existing file.
- **Viewing.** ContractProcessing distinguishes missing upload on placed crew, NO ASSIGNMENT and a file link. Query shows NO CONTRACT UPLOAD where applicable. ViewContractDoc:5497 uses a contract ID, SingleOrDefault and a hard-coded application/pdf response. Three .100 contracts have multiple files. The action body does not establish crew scope or verify PDF bytes. Future reads need an explicit file ID, contract ID, owner check and content validation.
- **Sign-on with replacement.** CrewSignOnContract:5640–5787 looks up the assignment, first replacement, joining crew, departing crew, departing assignment and corresponding contract. The POST rejects a missing signed date, negative duration or missing upload. Zero passes the duration check. It replaces the PDF, calculates the end, marks the joiner ON-BOARD, closes the departing contract, clears departing placement, changes planning flags and completes the replacement. It then checks the change's remaining replacements. The outgoing history object uses incoming contract dates and duration with outgoing crew details. This is a data-integrity risk.
- **Completion and exceptions.** PlanningController.CompleteCrewChange:1379–2169 also manages departure, arrival, sickness and completion, including ON SICKLEAVE and FINISHED CONTRACT. SaveSignOffPlan:3253, RemoveReplacementPost:2579 and SaveSickness:4259 are separate entry points. A future reader must not invoke these actions to infer state.
- **Extension.** PlanningController.ContractExtension:3469–3593 rejects a missing start, a start before sign-on and one more than six months ahead. The validation message mentions sign-off despite testing sign-on. It closes the old period one day before the new start, retains oldDuration in history, marks CONTRACT EXTENSION and creates a new ON-BOARD pair requiring upload. Historical duration uses integer days divided by 30, while the new projection uses calendar months.
- **Other changes.** TransferVesselPost:3658, SaveChangeContract:3838 and SavePromotion:4016 have separate paths for VESSEL TRANSFER, CHANGE CONTRACT and CHANGE RANK. All can close a previous period. Preserve the rank and placement on each period instead of projecting today's values onto earlier records.
- **Removal and rollback.** AdminController.EditContractPost:1102 clears WithContract without deleting the file. CrewContractController.RemoveContract:5841 only loads records and returns a view. DeleteContract:5790 finds an earlier history record by crew, dates, status, vessel and remarks, treats its assignment field as a contract ID, removes the successor and restores the prior end, duration and ON-BOARD status. AdminController.DeleteHist:721 can remove both linked records. PlanningController.DeleteAssignment:9918 and DeleteAssigned:10031 also touch weekly PDOS and anti-piracy schedules. No single generic delete captures these effects.

## Contract generation and sensitive dependencies

CrewContractController.CreateContract:264–505 builds a processing model. The standard profile exposes generation for ASSIGNED or ON-BOARD states, with disabled cases for unassigned or ongoing records. The Admin list also links Excel generation. Generating a form and viewing an uploaded signed copy are separate operations.

- CrewBackgrounds supplies the first beneficiary by ID. CrewPayrolls supplies allotment details, including regular, extra and emergency amounts. Missing data sets notices. Missing rank wages redirects to Crew Edit. These dependencies do not justify returning banking information in the combined tab.
- Travel documents 1, 2 and 1013 supply passport, SIRB and SRC data. Category 3 supplies licenses. Generation also uses vessel, CBA, principal, port, rank and prior Avior history.
- SalaryType normally comes from the vessel. A special branch for principal 1029 and rank 7 parses the AMS number and can select salary type 71 for a pre-2024 crew member with matching prior principal. The history lookup has no explicit ordering. Wage, allowance, bonus, extra, seniority, principal bonus and rejoining steps feed the model. The rejoining lookup uses the principal bonus flag. These details require business review before automation.
- EditContractWage and EditedContract:509–557 use TempData. PreparePdfToken and PrintContract:669–701 cache a processing model for ten minutes and render PDF. Other paths cover cadet and principal-specific agreements, MLC addenda and confirmations, high-risk addenda, letters of appointment, RFP, information sheets, bundled output and CreateContractExcel:4786–5163. Template fidelity and rendered values were not tested.

## Remaining implementation decisions

- Define how to identify an active period among conflicting or incomplete rows, how to resolve missing historical scope keys, and whether completed-record corrections propagate into existing history.
- Define retention, recovery and dependency handling for Admin deletions and reconciliation of legacy multiple-file contracts before enabling writes.

### Read-only acceptance boundaries

1. Resolve the signed-in user's crew scope on each request. Recheck the requested person and applicable period permissions before exposing any row, count, attachment or export. Test direct URLs and changed permissions.
2. Read assignments and contracts independently. Match only explicit same-owner links. Preserve multiple contracts and unmatched rows. Never attach a history record by numeric coincidence or use an unrelated replacement to expand access.
3. Distinguish actual movements, confirmations, projected dates, stored contract dates, file presence and WithContract. Preserve genuine missing values. Do not recalculate wages or update crew, assignment, contract, replacement or history records during reads.
4. Test missing rows, duplicates, cross-owner references, prior principal changes, stale flags and multiple attachments with synthetic fixtures. Verify no side effects. The [database report](../database/schema/contract-assignments.md) records the observed edge cases.
