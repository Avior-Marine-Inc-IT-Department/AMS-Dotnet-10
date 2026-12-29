# OLD AMS Personal Details editing audit

[Read-only profile](crew-profile.md) · [.100 verification](../database/schema/personal-details-edit.md) · [Shared write design](../architecture/crew-write-operations.md)

Static trace of the 2026-11-19 AviorCrewMgt source, verified against the test schema on 2026-12-29 UTC. References are relative to OLD AMS. The actions below were not executed. This matters because opening the legacy edit page can write to People. The existing NEW AMS profile remains read-only.

## Entry points and gates

| Path | Observed behavior |
|---|---|
| Controllers/CrewController.cs 1794–1821, Views/Crew/Edit.cshtml | Edit admits Admin, Manager, FleetA–G, User, Boomsma and Allotment. It loads by ID, parses Bday, writes Age as elapsed days divided by 365, marks the entity modified and saves before rendering. It sets the active tab and an allotment flag for exactly three rows. Missing ID returns 400. Missing person and invalid birthday are used before safe handling. |
| CrewController 1822–1913 | CrewEditViewPartial GET admits Admin, Manager, FleetA–G and Boomsma. It loads ranks, fleet choices and the crew with photos. Manager/Admin receive the fleet list, others get a GetFleetId-filtered list. Verify the distinct ViewData/ViewBag names against the Razor branch. A contract lookup uses the person ID as the contract key and an assignment query takes the first row. Neither establishes current service. The audit lookup is commented out. |
| CrewController 1914–2046 | POST also admits FleetManager. The level-2 audit filter runs before the action. The POST uses a broad TryUpdateModel list. The inspected action has no corresponding per-field role/status guard or explicit check of target fleet and principal. Query is absent from these edit attributes. Entry, child action and POST permissions differ. |
| Views/Crew/CrewEditViewPartial.cshtml 33–39, 450–478 | Multipart form, hidden ID, Save, Clear and return to list. Anti-forgery helper and confirmation variant are commented out. Clear resets browser inputs. No original RowVersion round trip was found. |

Roles above describe legacy code paths only. NEW AMS resolves Admin through SuperAdmins and Operations through assigned fleets and principal boundaries. Query stays read-only. Neither an OLD AMS role name nor the ability to see an edit link grants a NEW AMS write.

## Field inventory

The two editable movement statuses in the legacy form are ON-VACATION and NOT ASSIGNED. The POST binding list is broader than the UI. Form line numbers below refer to CrewEditViewPartial.cshtml. Models/Person.cs and Models/Crew.cs supply annotations.

| Fields | Legacy UI, binding and validation |
|---|---|
| ID, CrewNumber, SRNnumber (38–54) | Person ID identifies the target. AMS number disabled and excluded from the update list. SRN is numeric input with range and length 10 when provided. Keep it as text to preserve leading zeroes. |
| LastName, FirstName, MiddleName (61–92) | Required, 50 each. Editable only in the two movement statuses in Razor. All three bind regardless of status and are uppercased. |
| Bday, Age, BPlace (103–119) | Birthday and birthplace required by the model. US-style date picker. Age disabled and recomputed. Birthplace uppercased. Calendar age in NEW AMS remains authoritative for display. |
| Gender, CivilStatus (121–169) | MALE/FEMALE and SINGLE/MARRIED/SEPARATED/WIDOW dropdowns. SQL holds strings. Picker options alone do not validate posted values. |
| Address, City, EmailAddress, ContactNumber (180–201) | Address and city uppercased without null checks. Model has an email validator. Non-Admin POST additionally rejects empty email or contact. Admin bypasses those two checks. Contact annotation length is 50 although its message says nine digits. Email changes do not explicitly reset verification in this action. |
| RankID, FleetID (215–249) | Editable only in the two movement statuses. Manager uses the full dropdown branch. Others use the fleet ViewBag branch. Rank/fleet can propagate into existing service records as described below. |
| PrincipalID, VesselID (261–280) | Admin sees editable nested name controls and others disabled names. POST accepts scalar IDs, not those nested properties. Typing a name does not prove reassignment. |
| AviorStatus, EmploymentStatus, CrewStatus (290–346) | Admin sees editable AviorStatus text. Manager or FleetManager sees ACTIVE/INACTIVE only in the two movement statuses. NEW CREW/EX-CREW dropdown is active because the FleetA restriction is commented out. All three scalar fields bind. |
| Availability (358–364) | Readonly date-picker control in the two statuses, disabled otherwise. POST accepts a nullable date. |
| SSS, PhilHealth, Pagibig, TIN (381–402) | Legacy editors bind all four strings. NEW AMS currently restricts full government numbers to Admin. No permission to reveal or change them follows from general profile access. Never post placeholders back as identifiers. |
| Remarks, ExtraRemark (415–443) | Direct Remarks text for Admin, disabled plus hidden for others. Description disabled plus hidden. Separate add/history links. Hidden values are client input and can be stale. |
| MotherMaiden (449–450) | Editable plus duplicate hidden field of the same name. Bind a single value. |
| Photo (538–558, 669 onward) | Existing picture, local preview, multipart upload. Stored separately, described below. |
| SeaCrewNumber (563–568) | Shown for FleetID 3, confirmed FLEETC on .100. The create-time FleetC requirement is absent from ordinary edit. |
| Selected, Planned (573–581) | Admin-only checkboxes in legacy Razor. PlanningController also updates these flags. NEW AMS Admin cannot perform fleet planning. Do not infer a manual exception from the old controls. |
| Derived and excluded | Age, YearsInRanks, DateHired, Inactive, TotalAlert, Province, Nationality, EmailVerified, RegistrationApproved, RowVersion and CrewNumber are outside the direct update allowlist. |

## Save sequence and collateral changes

1. Before binding, the controller takes the highest assignment ID for the crew and the first contract pointing to it. It assumes an assignment exists and does not qualify that contract lookup by owner. It captures prior rank and fleet. The captured rank does not prevent unrelated saves from changing placement.
2. Model binding and validation precede the two extra contact checks. Failures can redirect with a notice or return the partial. No edit-time duplicate check was found. Create (1491–1656) checks rank, a different contact condition, FleetC number and an uppercased three-name match. This is not proof of a safe unique key.
3. A nonempty upload removes the first picture in the collection and adds a Picture row with base filename, supplied MIME type and buffered bytes. No content decoding, signature check or action-specific size limit was found there. NEW AMS reads type 1 separately. A missing upload must preserve the existing image.
4. After uppercasing fields, the action tests the **posted** AviorStatus. Outside ASSIGNED and ON-BOARD, exactly one contract causes rank and fleet to be copied to that contract and its linked assignment, even without a rank change or a placeholder check. The assignment lookup does not verify ownership. Missing links can fail. See the [measured cases](../database/schema/personal-details-edit.md#aggregate-findings).
5. Remarks equal to NRE sets EmploymentStatus to INACTIVE. There is no matching assignment to the Inactive bit. If fleet changed and the previously loaded contract still differs from the new fleet, CrewStatus becomes NEW CREW. The tracked contract may already have been modified by step 4.
6. Age and, when DateHired exists, YearsInRanks use elapsed days divided by 365. The latter uses hire date rather than verified rank tenure. The action marks the whole person modified, calls SaveChanges, and redirects to Edit/CrewDetails, which can write age again. The caught exception is RetryLimitExceededException. No stale-form resolution was found. Both Person and Crew declare timestamp properties, but loading a fresh entity during POST loses the version the user viewed.

## Parallel writers and audit evidence

- CrewController 2048–2193 handles license lookup and remarks separately. AddRemarksPartial requires an NRE type for NRE. It attempts to derive principal and vessel from the latest AviorHist using text lookups, with a fallback when no history exists. If history exists but lookups fail, required ownership may be unset. WITH HIGHER LICENSE requires a DocTypeID and copies its name. When remark and description are non-null it updates People, appends CrewRemarks and saves any staged NRE. This action itself does not deactivate employment. The separate SaveRemark returns errors without persisting. CrewRemarksPartial loads the history by crew ID.
- CrewMobileController 293–375 changes birth data, gender, civil status, contact details, four government numbers, SRN and availability by section for the current crew. It uses calendar age. Mobile verification and AdminController registration approval are separate paths. A concurrent mobile update can invalidate a desktop edit.
- PlanningController changes Selected and Planned in operational workflows. Contract, assignment and status corrections require their own approved authority. CrewController.Delete 3162 onward is a destructive operation outside Personal Details.
- Models/Audit.cs 31–95 writes an independent request record in OnActionExecuting. Level 2 serializes cookies, headers, files, form, query and parameters. An entry may precede a rejected or failed edit. Do not replay this payload or equate URL matches with completed changes. The [shared design](../architecture/crew-write-operations.md) defines separate success and failure handling.

## Training exception and role boundaries

Query alone is strictly read-only. Admin handles manual corrections. Fleet planning belongs exclusively to Operations. Training has a separate Solvang editing exception. Its presence in QueryController does not grant edit rights to ordinary Query users.

Views/Query/CrewProfileViewPartial.cshtml 7–25 and Controllers/QueryController.cs 3427–3476 gate editing on FleetID 8. EditProfile validates an anti-forgery token and checks the stored fleet. The action does not itself test Training membership. The separate AddCrew path at 3342–3381 uses FleetID 8 and PrincipalID 1046. The .100 lookup confirmed Fleet 8 is SOLVANG, principal 1046 is SOLVANG PHILIPPINES INC. and principal 8 is MINSHIP. All ten Fleet 8 records matched principal 1046. Never use principal 8 to identify Solvang.

EditProfile accepts SRN, names, birth date and place, gender, civil status, address, city, email, contact number, employment and crew status, availability, government identifiers, remarks and description, and SeaCrewNumber. It calculates calendar age. It excludes AMS number, rank, fleet, principal, vessel, AviorStatus, planning flags, mother's maiden name and photo. It does not apply the main edit form's movement-status restrictions or contract and NRE side effects. Training follows this allowlist within authorized scope for stored FleetID 8 only. PrincipalID 8 does not grant access.

## Confirmed editing rules

Within authorized crew scope, mask SSS, PhilHealth, Pag-IBIG and TIN by default. Use an eye button to reveal individual values. Verify access on the server for each reveal and edit.

| Role | Reveal government identifiers | Edit government identifiers |
|---|---|---|
| Query | Yes | No |
| Admin | Yes | Yes, manual corrections |
| Operations | Yes | Yes |
| Training | Yes within the Solvang exception | Yes for FleetID 8 under the legacy allowlist |

Query may reveal government identifiers but cannot reveal bank account numbers. The current implementation still limits government identifier reveal to Admin. This matrix defines the target behavior.

Personal Details saves must never propagate rank or fleet changes to completed contracts or historical assignments, including when only one contract exists. Only Admin may explicitly correct those records with the required reason, requester, editor, previous and updated values in the audit trail.

## Confirmed maintenance rules

These rules supersede conflicting legacy behavior for the upcoming implementation. The existing profile remains read-only.

### Service links and history (4)

Prevent new missing or invalid links between contracts and assignments. Validate both the link and crew ownership in the same transaction. Never silently relink by name, latest row or numeric coincidence. Existing missing links require an Admin alert for review. Include the six missing links found in the single-contract subset, and check both directions across the full dataset. Keep the original records visible. Do not propagate a rank or fleet update through an unresolved link. Only a separate audited Admin correction can change completed contracts or historical assignments.

### NRE and inactivity (5–8)

- Follow the OLD AMS desktop sequence. Recording the NRE remark creates the remark and NRE evidence. Saving Personal Details with NRE still current changes EmploymentStatus to INACTIVE. Use the persisted remark for that decision. Do not make a GET request trigger the transition.
- Only Admin may remove an NRE remark. This includes replacing it with a different current remark or clearing it indirectly. Removal never automatically reactivates employment. Preserve prior evidence.
- Inactive has independent consumers and timing. Do not synchronize it with EmploymentStatus or change the 1,220 existing differences. See the [flag investigation](../database/schema/personal-details-edit.md#inactive-flag-investigation).

### Duplicate detection (9–11)

Include active and inactive records in comparisons. Exclude the same person when editing. Do not treat absent optional values as matching identifiers. Retain the legacy three-part name comparison for creation, changing its result to a warning.

| Comparison | Behavior |
|---|---|
| AMS number | Prevent creation or assignment of duplicate numbers. Keep the generated number outside the ordinary edit form. Preserve existing rows. |
| SRN | Validate the ten-digit text format when supplied, preserving leading zeros. Alert on duplicates and allow saving. |
| SeaCrew number | Alert on duplicates and allow saving. |
| Exact last, first and middle names | Warn at crew creation even when the matching person is inactive. Allow the new record because different people can have the same name. |
| Name plus date of birth, email, contact number, SSS, PhilHealth, Pag-IBIG, TIN | No duplicate check. Existing format and required-field rules remain separate. |

Existing duplicates remain editable as in OLD AMS. No blanket cleanup, automatic merge or Admin resolution queue was confirmed for personal identifiers. A warning must not disclose another person's details outside the actor's scope.

### Email and Personal Details activity (12–14)

Email changes preserve EmailVerified and RegistrationApproved. Retain OLD AMS request-level activity tracking for Personal Details. Do not impose contract-specific requirements for a separate requester, mandatory correction reason or structured old/new values on every ordinary edit. Only Admin and Operations can view Personal Details activity within their allowed scope. Query and Training alone cannot. This does not change the previously agreed audit rules for other modules.

Use the [shared audit design](../architecture/crew-write-operations.md#audit-and-recovery) for safe storage. Preserve useful request context without copying raw cookies, headers, query strings, form contents or sensitive identifiers. Label requests separately from successful commits.

### Editing interface (15–17)

Use inline editing on laptops and desktops. Group Edit, Save and Cancel by the panel being changed when that keeps the affected fields clear. The exact placement and number of controls remain a layout decision. Mobile Personal Details is view-only. Do not render editing controls on the mobile layout. Viewport size cannot establish server authorization.

## Decisions still open

The numbered permission review is complete. Implementation must still define how the desktop-only editing rule is enforced beyond presentation if a trusted device restriction is required. No schema change, write endpoint or data repair is enabled by this audit.
