# OLD AMS crew profile audit

[Profile requirements](crew-profile.md) · [Crew scope](../authorization/crew-scope.md) · [Security](../architecture/04-security.md)

Source review of the 2026-11-19 OLD AMS snapshot. Controller references use file names under `Controllers` and line numbers in that snapshot. The matrix describes Razor controls and controller branches. It does not certify effective permissions for a live account. NEW AMS rules take precedence where they differ.

## Entry points and visible actions

Compare `Views/Query/ProfileView.cshtml` with `Views/Crew/Edit.cshtml`. The latter selects Admin or ordinary partials using the signed-in role. Operations here means the ordinary crew maintenance path. The legacy fleet role names are not a complete mapping to NEW AMS grants. The separate `Crew/CrewProfile` view has fewer tabs and uses the ordinary assignment partial even for Admin. The crew list also links to Query.

| Section | Query/ProfileView | Operations through Crew/Edit | Admin through Crew/Edit |
| --- | --- | --- | --- |
| Personal Details | Query partial enables selected fields for fleet 8 | Crew edit partial, photo and remarks controls. Manager and FleetManager have additional conditions. | Same partial with special controls for principal, vessel, Avior status and remarks |
| Documents | 13 tabs. Add control depends on Processing, Training or ProcessingManager. | Same tab headings, crew document entry and category-specific controls | Same headings. Admin also has a move-to-medical-history action. |
| Crew History | Avior, other jobs and medical history. Performance tab exists but its content call is commented out. | Four histories including performance, with add controls and sea service printing | Same history area, subject to partial-specific checks |
| Allotment | Shared list. Query suppresses edit and delete links. | Add form and shared list with conditional edit and delete | Same shared controls |
| Beneficiary | Shared list. Query suppresses edit and delete links. | Add form and shared list with conditional edit and delete | Same shared controls |
| Assignment | No dedicated tab | ViewCrewAssignment | ViewCrewAssignmentAdmin |
| Contracts | CrewContractViewPartial with document viewing | ContractProcessing includes creation, Excel, upload and conditional removal controls | ContractProcessingAdmin includes creation, Excel, upload and edit controls |

The shared payroll and beneficiary partials test several roles including Query before rendering maintenance links. A combined account can therefore see different controls from an Operations-only account. Resolve effective grants explicitly in NEW AMS. A Query membership must never expand an operator's fleet.

## Data and behavior by section

Names below are legacy Entity Framework sets. Verify physical table names, keys, nullability and constraints against an approved database before writes. NEW AMS already reads People, CrewAssignments and CrewContracts. Use the internal crew ID for relationships and CrewNumber for the displayed AMS number.

### Personal Details

`Crews` inherits person data through the Crew model. See [field mapping](crew-profile.md#personal-details). QueryController.cs lines 3429 onward restrict updates to fleet 8 and list editable fields including employment status. This check alone does not establish Training permission. The Query list excludes rank, fleet, principal, vessel, Avior status, computed age and planning flags.

CrewController.cs lines 1917–2035 accept a wider field list. Non-Admin saves check for an email. The action replaces uploaded photos, uppercases names and address fields and approximates age by dividing elapsed days by 365. Use completed birthdays instead.

Three save effects require explicit business decisions before editing is migrated.

- Remarks equal to `NRE` set employment to INACTIVE. Apply deactivation authorization even when initiated through remarks.
- A fleet change can reset crew status to NEW CREW when the last linked contract has a different fleet. Route transfers through the privileged workflow.
- Outside ASSIGNED and ON-BOARD, exactly one contract causes the save to copy rank and fleet into that contract and its assignment. Confirm whether historical records may be changed.

### Documents

`CrewDocs` associates a crew ID with category, type, document number, issue date, expiration, status and attachment metadata. The travel partial also uses alert count and days before expiry. Authorize metadata, file access, upload, replacement, deletion and history moves separately.

CrewController.cs lines 2313 onward check category and type. The standard upload branch checks PDF or JPEG except type 1023. QueryController.cs lines 578–629 vary type selection for Training. CrewDocController.cs lines 237 onward distinguish types 110 and 111, issue year and 30/180-day warning paths. Document the type names and date boundaries before reusing these rules. Do not apply one expiry window to every category.

### Crew History

| Source | List content and behavior |
| --- | --- |
| AviorHists and AviorCrewHist | Fleet, principal, vessel, vessel type, gross tonnage, rank, contract dates, duration, status and remarks. Check assignment links when reconciling service history. |
| CrewEmployHists and CrewHist/Index | Vessel, type, tonnage, agency, principal, rank, sign-on, sign-off and months aboard. CrewHistController.cs lines 58–73 divide elapsed days by 30 using integer division. Confirm rounding and invalid date handling. |
| CrewMedHist | Medical type, document number, issue and expiry dates, remarks and attachment indicator |
| CrewPerfHists | Performance type and supporting file. Decide who may view appraisals independently of document access. |

### Allotment

`CrewPayrolls` holds profile allottee records keyed by CrewPayID. The shared list displays name, relationship, address, phone, bank, account and regular, extra, emergency and total amounts. CrewPayrollController.cs lines 50–114 resolve the relationship and increment the allotment number. A positive submitted total selects SPECIAL ALLOWANCE and zeros the components. Otherwise the action keeps the components and stores zero as total. Verify calculation ownership with [Allotment](../allotment/README.md) before implementing edits. Separate visibility of bank details from authority to change payroll.

### Beneficiary

`CrewBackgrounds` uses CrewBackgroundID. The list shows full name, relationship, address, phone and contact person details. The add model also contains birthday, sex, OWWA and PhilHealth flags. CrewBackgroundController.cs lines 31–93 check all three name parts, relationship, address and contact number for null. Confirm treatment of beneficiaries without a middle name. Keep beneficiary records independent of allottees.

### Assignment

**Viewing an assignment can change stored data in OLD AMS.** CrewAssignmentController.cs lines 57–184 select the highest assignment and contract IDs separately. Both display actions clear principal and vessel for ON-VACATION or copy current assignment fields in other handled cases. They set the contract's assignment ID and call SaveChanges. NEW AMS profile reads must leave all three records unchanged. Verify missing rows, mismatched links and backdated events without repairing them on read.

The add action at lines 313–430 checks rank, fleet, vessel, principal, departure and sign-on. Its overlap check compares both dates with the last vacation assignment's arrival. Departure confirmation selects ON-BOARD or ASSIGNED. The action updates crew placement and creates a linked contract with ASSIGNED status. Confirm sequencing and status differences with [Planning](../planning/README.md) before implementing a transactional write.

### Contracts

`CrewContracts` links to crew and assignment. The three views reference rank, principal, vessel, signing date, start, end, duration, status and remarks. QueryController.cs lines 1126 onward and CrewContractController.cs lines 5553–5639 use highest IDs for display. Ordinary processing derives values from assignment and confirmation flags, including FINISHED CONTRACT. Admin has a separate lookup path. Keep display calculations separate from persisted corrections and from the latest qualifying event used for principal access.

## Verification before release

1. Compare the same active record under Query, fleet Operations, Operations with Query, scoped Admin and SuperAdmin. Repeat with an excluded principal, another fleet and inactive employment. Check section responses and file ownership independently of navigation.
2. Verify Query alone cannot update fleet 8. Exercise the authorized Training exception separately. Confirm Admin grants explicitly. Existing SuperAdmin-only inactive access, reactivation and transfer rules remain in force.
3. Compare stored crew, assignment and contract values before and after repeated profile requests. Include no assignment, no contract, historical corrections and ON-VACATION. Expect no writes.
4. Before enabling mutations, settle NRE, historical corrections, medical and banking visibility, and each team's document and contract actions. Test restricted fields submitted through ordinary saves.

These checks are proposed acceptance tests. No live role sessions, database changes or runtime tests were performed for this review.
