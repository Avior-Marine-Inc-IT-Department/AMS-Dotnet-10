# OLD AMS Beneficiary and Allotment audit

Reviewed 2026-12-28 against the 2026-11-19 AviorCrewMgt snapshot and the [.100 database verification](../database/schema/beneficiary-allotment.md). References below are relative to that snapshot. This is a static trace plus read-only SQL verification. No OLD AMS actions, exports, messages, payroll jobs, changes or deletions were executed.

## Profile boundary

The combined NEW AMS tab covers two independent lists. Beneficiaries and their emergency contacts live in CrewBackgrounds. Payment recipients and standing instructions live in CrewPayrolls. A beneficiary may also receive money, but the database supplies no link to establish that identity. A name, relationship, account, list position or repeated AllotNumber cannot join the lists. Monthly payroll, deductions and sent slips have a separate lifecycle.

| Entry point | OLD AMS behavior |
|---|---|
| Views/Crew/Edit.cshtml 42–139, 620–754 | Separate Allotment and Beneficiary tabs. Add modals, shared list partials, return to crew list and an allotment note export dialog. |
| Views/Crew/CrewProfile.cshtml 42–91 | Also hosts both add forms and list partials. |
| Views/Query/ProfileView.cshtml 24–45 | Calls the two list partials without add forms. Views/Query/CrewProfile.cshtml 474–480 contains empty panels, so the file name alone does not identify the working view. |
| CrewMobileController 305–306, 378–510, 949 onward | Loads both collections. Separate JSON beneficiary add, update, fetch and delete. Mobile reads period slips from PayrollContext. |

The profile partials fetch all matching CrewID rows without a defined display order. The SQL checks found up to 12 beneficiaries and four instructions. A read-only implementation must preserve both collections, including incomplete records and records beyond legacy form limits, with independent empty states and stable row keys.

## Beneficiary and emergency contact

Source files are Models/CrewBackground.cs, Controllers/CrewBackgroundController.cs and Views/CrewBackground/*.cshtml.

- ViewCrewBackgroundPartial (144–216) shows the surname-first BenFullName, relationship, address, phone and a separate contact name, relationship, address and mobile number. The derived name uses BenLasttName, including the double t. Birthday, stored age, sex and agency flags exist beyond the compact summary.
- AddCrewBackground (23–92) accepts a route crew ID. The POST uses an anti-forgery token, model state and explicit null checks for surname, first and middle names, relationship, address and contact number. Relationship is free text. A null birthday is permitted in SQL but the action parses it unconditionally. Both desktop writes use integer elapsed days divided by 365, which can diverge from calendar age. Mobile accepts a posted age. Stored age is a snapshot and cannot be assumed current.
- ADD ENTRY (SelectedInput 1) stores the separate contact, sex and OWWA and PhilHealth flags. SAME AS ABOVE (2) copies the beneficiary name in first-middle-last order, relationship, address and phone to the contact fields. That branch omits sex and both flags, losing submitted values. Contact fields are copies, with no persistent synchronization indicator.
- EditBenificiary and EditBenificiaryPost (94–141, legacy spelling) use CrewBackgroundID. The update allowlist includes CrewID, contact fields, birth data, sex and flags. Successful desktop add/edit returns to Crew/Edit with CrewDetails selected. EditCrewBackgroundPartial (218–245) is a separate projection.
- Delete (247–279) removes the row after a link confirmation. Mobile creation derives the owner from GetCurrentCrew. Existing-record operations look up beneficiary IDs separately. A record ID alone does not establish ownership.

## Allotment instructions

Source files are Models/CrewPayroll.cs, Controllers/CrewPayrollController.cs and Views/CrewPayroll/*.cshtml.

| Path | Behavior and migration implications |
|---|---|
| ViewCrewPayPartial 245–321 | Displays recipient name, relationship, address, contact, bank/branch, full account number and regular, extra and emergency amounts in US dollars. FLEETC sets IsYokohama and also shows special allowance. This checks the current fleet code rather than an individual principal ID. |
| AddCrewPayroll 27–111 | Loads Relationships, converts a posted numeric selection to stored Relation text, uses route CrewID and validates an anti-forgery token. AllotNumber is assigned from the incoming value plus one although the binding list omits it. The fetched collection does not supply a unique sequence. |
| EditPayroll 115–214 | Reads by CrewPayID and resolves the relationship label again. The Razor edit form wraps legacy Amount in an Admin condition. The action allowlist includes Amount independently. AccountNo is a string limited to 14 characters. |
| EditPayrollModel 217–243 and EditCrewPayPartial 325–349 | Alternate update and projection paths cover a narrower set of legacy fields. They cannot substitute for the ordinary component workflow. |
| Delete 352–384 and UpdateAllotmentType 396–434 | Physical removal by CrewPayID. Separate bulk code labels the first instruction regular and subsequent entries extra for groups of one to three. There is no corresponding unique database slot. |
| CrewController 1813–1817 and AllotmentController 2648 onward | Crew sets a flag at exactly three rows. The edit page includes an add trigger. SelectedCrewInfo preloads at most three instructions without explicit ordering. This is not a reliable cap or priority rule. |

### Amount semantics

1. Add treats positive TotalAllotment as SPECIAL ALLOWANCE and clears regular, extra and emergency. Otherwise it keeps the submitted ordinary components and type and writes zero special amount.
2. Edit requires a positive TotalAllotment **and** zero ordinary components to take the special branch. Otherwise it clears TotalAllotment. The different handling of mixed input is material even though no mixed positive special rows were observed.
3. TotalAllotment on CrewPayrolls is not a calculated grand total. Amount is another independent legacy value. CrewDocController 2748 sums the three ordinary components. The PDF code reads Amount. These values differ on 3,532 instructions. A row with zero ordinary and special values can still have a legacy amount.
4. No database FK links the stored relationship string to Relationships. Historical or missing labels must not cause an instruction to disappear through an inner join.

## Export and downstream use

- Views/Crew/Edit.cshtml calls AllotmentController.GetAlloteeDetails, ExportToPDF and DownloadPDF (7952–8118). The dialog loads recipient and bank data and selects the BOW slip or allotment note. Generation re-reads profile records, stamps template fields and flattens the PDF. The indexed account loop stops after 12 characters and dereferences a nullable account. The note also sets the same unindexed beneficiary, bank and account fields inside the loop, so later recipients can overwrite earlier values. The note's beneficiary comes from AllotName.
- Generated files use surname-based names in a shared TempPDF directory and a filename-based download. This creates collision and confidentiality risks. These are generated outputs, separate from uploaded document attachments and monthly payslips. Generation, viewing generated files and access to banking data require explicit authorization.
- CrewContractController 99–100, 2396–2402, 3880–3886 and 4795–4959 reads profile lists and uses ForOwwa and ForPhilHealth for form population. PlanningController 5290–5291 and 5401 onward takes the first beneficiary and instruction for spreadsheet fields without an explicit priority. Neither establishes a unique primary recipient.
- CrewController 3174–3193 explicitly removes dependent profile rows during crew removal. The database has no cascade for these links.

## Payroll and alerts

DAL/CrewContext.cs and DAL/PayrollContext.cs map separate catalogs. The eight empty crew-catalog period tables must not be used to infer missing payroll history. The populated path is CrewTempAllotments → CrewTempAllotees → recipient costs and deductions in PayrollContext. See the [verified period links and exceptions](../database/schema/beneficiary-allotment.md#separate-aviorpayrolldatabase).

| AllotmentController lines | Workflow |
|---|---|
| 159–529, 733–1253, 1297–1624 | Select new, in-process or completed periods, add principals, carry forward period data, edit temporary records, handle exchange rates and templates. |
| 1916–3039 | Onboard and vessel selection, profile instructions, wage and social cost lookup, crew addition. Prefill copies ordinary components, bank and recipient details into a separate period workflow. |
| 3065–4337 | Recipient edits, deletion, social costs, deductions, list export and spreadsheet import. Period amounts and currency conversions have their own rules. |
| 4386–4485 | EditTempPeriod invokes CompletingPeriodProcess. It marks the temporary period completed, creates a PayrollPeriods row and assigns its ID and completed status to the matching temporary allotments. The separate CompletePeriod path at 1003 compares PayrollPeriodID with a temporary ID. The two ID spaces cannot be used interchangeably. |
| 4486–5777, 5778–7129, 7300–7951, 8119 onward | Historical and additional imports, temporary imports, individual and bulk slips, sending, payslips, exports, conversion and recomputation. A completed period can still be stored in CrewTemp tables. |

AlertController.AllotmentAlertView (2561–2565) reads PayrollContext.AllotmentMissingCrews. Four rows existed. The read action does not establish how they were produced or resolved. A missing profile instruction alone does not establish an alert. No alert generation, payment or automatic synchronization was exercised.

## Access and audit evidence

The two shared list views disable edit/delete for Accounting, Allotment, Processing, Recruitment, Noatun, Atria, Manager, Training, Query, pni, Hydra, QAM, ProcessingManager and Boomsma. Other viewers reach links in the alternate branch. Query's shared view renders bank details without masking. Both desktop delete attributes list Admin, Manager, FleetA through FleetG, User and Processing. Manager and Processing therefore differ between view and controller. The add/edit actions lack equivalent local role attributes. FilterConfig registers HandleError. These observations describe source behavior only, not effective deployment permissions.

Both controllers decorate add with Audit level 1 and edit/delete with level 2. The list code defaults to No Audit Record! and the last-modified queries are commented out. The [.100 SELECT audit](../database/schema/verify-beneficiary-allotment.sql) counted matching audit URL prefixes below. These are request traces, not verified successful changes or proof of field-level history.

| URL family | Add | Edit | Delete |
|---|---:|---:|---:|
| CrewBackground | 6,942 | 3,439 | 721 |
| CrewPayroll | 5,006 | 8,344 | 623 |

## Read-only implementation

The [Application service](../../AviorCrewMgt.Application/Crewing/CrewBeneficiaryService.cs) and [SQL reader](../../AviorCrewMgt.Infrastructure/Crewing/CrewBeneficiaryReader.cs) are registered in Web. Both lists resolve through current crew scope. SQL selects independent result sets ordered by CrewBackgroundID and CrewPayID. There is no recipient cap, name matching, relationship lookup requirement or implicit payroll join. An authorized crew member may have two empty lists. The service checks the target and every returned owner. Age uses the calendar birthday and returns no age for a missing or future date. Fleet C is identified by FleetCode. The five stored decimal amounts remain distinct.

The profile returns HasAccount and CanRevealAccounts, with no account digits even for Admin. RevealAccountForUserAsync resolves scope again. Only the existing SuperAdmin scope or Operations with a valid fleet assignment qualifies, including Operations with a principal restriction. Query-only principal scope never authorizes reveal. The SQL lookup requires an exact CrewPayID belonging to the authorized person. Blank or inaccessible accounts return null. GET /Crew/Profile/{id}?beneficiaries=true returns the full profile or the section partial for X-Profile-Section requests. Two independently scrollable tables display beneficiaries and allotments. Admin and Operations see disabled Add and Edit controls pending write support. Query has no maintenance controls. A populated account shows a fixed mask with no trailing digits. Only authorized readers receive an eye button. POST /Crew/RevealAccount/{id} requires a valid anti-forgery token and an instructionId form field. It returns an uncached JSON string or 404 for unavailable or unauthorized records. The UI clears the previous value when another is shown, after 15 seconds, when the page is hidden or when the section is replaced. Bank numbers are omitted from print.

[Tests](../../tests/AviorCrewMgt.Tests/CrewBeneficiaryTests.cs) cover authorization, age and mixed owners. Synthetic LocalDB verified the two independent result sets, four repeated slot numbers, null accounts, leading zeros, principal and ownership checks. The .100 smoke check used the normal profile read and an out-of-fleet denial only. It did not request any real account number.

## NEW AMS permission matrix

All permissions require the crew to be within the reader's authorized scope. Profile reads and scoped account reveal are implemented in the backend. The responsive MVC tab is available. Mutations, audit views, exports and payroll files remain pending.

| Permission | Query | Admin | Operations |
|---|---|---|---|
| View beneficiaries, emergency contacts, sex, birth data and OWWA/PhilHealth flags | Yes | Yes | Yes |
| Add, edit or delete beneficiaries and contacts | No | Yes | Yes |
| View allottee details and amounts | Yes | Yes | Yes |
| Reveal full bank account number with eye control | No | Yes | Yes |
| Add instructions (6, legacy behavior) | No | Yes | Yes |
| Edit recipient, bank and ordinary amounts (7, legacy behavior) | No | Yes | Yes |
| Edit legacy Amount (8, legacy interface) | No | Yes | No |
| Edit special allowance for eligible crew | No | Yes | Yes |
| Delete instructions | No | Yes | Yes |
| Generate and print allotment notes and BOW slips | No | Yes | Yes |
| View and download monthly payslips | Yes | Yes | Yes |
| View beneficiary and allotment audit records | Yes | Yes | Yes |

Items 6–8 and 14 are confirmed to follow OLD AMS. CrewController.Edit 1794 admits Admin and FleetA–G. The add form and ordinary editors support both. Views/CrewPayroll/EditPayroll.cshtml 97–105 displays Amount only for Admin. The legacy update binding does not enforce that field restriction. These role mappings are based on intended UI paths, not every callable endpoint.

Account numbers start masked. Query has no full-number access. Query sees a fixed mask for populated accounts. Do not send raw numbers to Query through HTML, JSON, audit payloads, document previews or payslips. The policy for existing unredacted payslips needs resolution before exposing those files.

### OLD AMS baseline for items 14–20

14. No enforced beneficiary maximum was found. No server-side three-recipient cap was found in the profile. Keep existing fourth instructions visible. The three-slot payroll prefill and equality flag are separate from profile validation.
15. Desktop add explicitly checks all three name parts, relationship, address and contact number. Date parsing effectively requires birth date. Separate emergency contact fields have no equivalent null check.
16. SAME AS ABOVE copies contact details and omits sex and agency flags in the legacy add path. This is a data-loss discrepancy, not evidence that flags should be cleared intentionally.
17. FLEETC controls the special allowance UI. See the distinct add and edit rules under Amount semantics.
18. The indexed PDF fields use Amount and up to 12 account characters. The single note fields are overwritten for each recipient. The last iteration is not a documented priority. No safe long-account or deterministic recipient rule is established by this behavior.
19. The examined desktop actions log requests and prompt for delete confirmation. No mandatory reason, independent approval or completed-payroll rewrite was found in these actions. Stored period data is independent.
20. AllotmentController 4760–4821 and 5060–5094 collects unresolved crew, contract and vessel matches in import session state. The send path at 6221–6293 has a separate persisted NO EMAIL / FAILED TO SEND ALLOTMENT SLIP branch. Its recipient check uses OR between non-null and non-empty, making the failure branch unreachable for ordinary string values. No automatic clearing rule was established. The four existing alert records cannot be attributed to that branch from this evidence.

For read-only acceptance, test direct access outside scope, independently empty collections, multiple flagged contacts, missing dates, repeated numbers, four instructions, unmatched relationships, legacy-only amounts and special allowance. Verify restricted bank fields are absent from unauthorized payloads and period data cannot expand crew access.
