# Crew profile

[Crewing](README.md) · [Authorization](../authorization/README.md)

The [verified test schema](../database/schema/crew-profile.md) confirms that Selected and Planned are independent, non-nullable flags with zero defaults.

**Status** — The responsive crew list links to Personal Details. Authorized users can also open [Documents](crew-documents-audit.md#read-only-implementation-boundary). [Contract/Assignments](contract-assignments-audit.md) is also available. Crew History shows earlier assignments with their contracts, other jobs, medical and performance/appraisal records. [Beneficiary/Allotment](beneficiary-allotment-audit.md#read-only-implementation) shows contacts and standing instructions. Only Personal Details supports inline editing. The other four sections remain read-only.

## Inline Personal Details

The [MVC controller](../../AviorCrewMgt.Web/Controllers/PersonalDetailsController.cs) checks capabilities before the browser adds panel controls. Edit appears at 992 CSS pixels and above when the account, stored record, audit table and receipt key permit it. Personal information also contains the photo editor. Employment and planning groups the separate crew status, employment and placement operations. Planning flags remain read-only.

The client sends changed fields and the version it opened. The server requires the authenticated actor, route ID, anti-forgery token and desktop layout header. It rejects mobile browser hints. Headers and width are presentation signals and cannot attest to device identity. The application independently authorizes every operation under lock. Refresh after a conflict. Successful saves refresh the summary and Personal Details without a page transition.

## Responsive viewing

The [crew list](crew-list.md) searches and filters authorized records in SQL. Access administration previews do not link to profiles. The [profile](../../AviorCrewMgt.Web/Views/Crew/Profile.cshtml) groups personal, planning, contact, government and remarks fields in collapsible panels. Two columns become one on smaller screens. The identity header stays visible on larger displays. Sections appear in order as Personal Details, Documents, Contract/Assignments, Beneficiary/Allotment and Crew History. Switching active sections fetches only the content below the tabs, preserves the identity header and list state, and supports browser Back and Forward. See the [future mobile review](../architecture/07-future-architecture.md#127-mobile-information-needs).

The initial page omits full government numbers. For authorized viewers it shows at most the last four digits. POST /Crew/{id}/Personal/Reveal requires an antiforgery token and repeats the profile authorization check before returning one requested value. The client masks the value again after 15 seconds, when switching identifiers, leaving the tab or closing the panel. The AMS number and SRN have copy controls in browsers that provide clipboard access.

The [controller](../../AviorCrewMgt.Web/Controllers/CrewController.cs) resolves the authenticated identity for both GET /Crew/Profile/{id} and GET /Crew/Photo/{id}. Missing and inaccessible records return 404. Crew responses disable caching. Photos use JPEG or PNG signatures and nosniff. Initials provide a fallback. The current business date uses the Web server's local calendar pending time zone confirmation.

## Read-only service

The [Personal Details edit audit](personal-details-edit-audit.md) records the legacy save paths and confirmed rules. The [write foundation](../architecture/crew-write-operations.md) lists deployment prerequisites.

Use [CrewProfileService](../../AviorCrewMgt.Application/Crewing/CrewProfileService.cs) with the authenticated account ID and requested People.ID. Both GetForUserAsync and GetPhotoForUserAsync resolve scope on every call. Invalid, unavailable and unauthorized records return null. A legacy Admin name alone grants no access. The service uses current read scopes. Future explicit profile permissions must be applied here as well.

The [reader](../../AviorCrewMgt.Infrastructure/Crewing/CrewProfileReader.cs) and list share [SQL filtering](../../AviorCrewMgt.Infrastructure/Crewing/CrewScopeSql.cs). The [Application policy](../../AviorCrewMgt.Application/Authorization/CrewProfileAccess.cs) checks the returned target again. Current placement is displayed independently of the effective principal used for authorization.

Interim decisions pending business confirmation

- Only SuperAdmins receive masked suffixes from the initial profile. The separate reveal endpoint allows scoped Admin, Operations, Query and Training for Fleet 8. SRN remains visible to authorized profile readers.
- AgeOn takes the caller's business date. Missing or future birth dates yield null. February 29 birthdays advance on February 28 in non-leap years.
- The photo query selects the highest FileId with Picture type 1 and nonempty content for that person. The profile itself returns only HasPhoto.

[Automated tests](../../tests/AviorCrewMgt.Tests/CrewProfileTests.cs) cover policy, service and age behavior. Synthetic LocalDB checks exercised the list, profile and photo readers. The .100 shared test database also passed scoped list retrieval, profile retrieval and out-of-fleet denial with Microsoft.Data.SqlClient. These reader checks do not cover a signed-in browser session.

The local test connection uses mandatory encryption and an exact certificate pin in the Web user secret. The observed SQL Server fallback certificate was pinned on first use. A changed certificate requires independent verification before replacing the pin. The server negotiated obsolete TLS 1.0 during testing. The pin does not upgrade the protocol. Keep this configuration specific to the test environment.

## Personal Details

| Group | Required display fields | OLD AMS mapping or open decision |
| --- | --- | --- |
| Identification | AMS number, SRN, profile picture | OLD AMS displays `CrewNumber` as AMS NO. The tooltip describes four year digits, two month digits and three sequence digits. SRN maps to `SRNnumber`. Check photo selection where multiple files exist. |
| Name | Last name, first name, middle name | `Person.LastName`, `FirstName`, `MiddleName` |
| Personal information | Birth date, automatically computed age, birthplace, gender, civil status, mother's maiden name | `Bday`, `BPlace`, `Gender`, `CivilStatus`, `MotherMaiden` |
| Contact | Address, city, email, contact number | `Address`, `City`, `EmailAddress`, `ContactNumber` |
| Placement | Rank, fleet, principal, vessel | Related records identified by `RankID`, `FleetID`, `PrincipalID`, `VesselID`. Verify display values when between assignments. |
| Status | Avior status, employment status, crew status | Preserve three distinct fields. See below. |
| Planning | Availability, selected for planning, planned | `Availability`, `Selected`, `Planned`. Preserve both flags independently. Verify who changes each and when. |
| Government identifiers | SSS number, PhilHealth number, Pag-IBIG number, TIN | `SSS`, `PhilHealth`, `Pagibig`, `TIN` |
| Remarks | Remarks, remarks description | `Remarks`, `ExtraRemark`. OLD AMS also exposes remarks history. |

Age must update automatically from birth date. Calculate completed years on the applicable business date. OLD AMS has a stored age field. Verify whether any legacy consumer requires synchronization separately. Confirm business time zone, leap-day treatment and handling of missing or invalid dates. See [age maintenance](../architecture/07-future-architecture.md#121-crew-age-maintenance).

| Status | Business meaning | Values identified |
| --- | --- | --- |
| Avior status | Assignment or operational state | Examples include ON-VACATION, ON BOARD, ASSIGNED, NOT ASSIGNED and SICKNESS. Verify exact stored spelling, including ON-BOARD, before mapping labels. |
| Employment status | Active or inactive employment | ACTIVE, INACTIVE |
| Crew status | New or returning crew classification | Ex-crew, new crew |

Use employment status for inactive profile restrictions. Do not infer inactivity from Ex-crew. The principal used for [access decisions](crew-list.md) may come from contract history. Verify the principal shown on the profile independently.

## Remaining sections

The [Contract/Assignments audit](contract-assignments-audit.md) traces the combined tab's legacy data sources, role differences and unresolved decisions.

See the [legacy profile audit](legacy-profile-audit.md) for the differences between Query, Operations and Admin, including additional tabs in the edit and query screens.

These are OLD AMS observations from `Views/Crew/CrewProfile.cshtml`, its action references and related models. Model fields are candidates for review. Their presence does not establish that every field is displayed, editable or available to every viewer.

| Section | Legacy content | Source to trace |
| --- | --- | --- |
| Documents | Travel documents, visas, licenses, flag states, medical, training, other training, in-house training, other crew documents, company forms, principal forms, accounting forms and appraisal forms. Common fields include category, type, number, issue date, expiration, status and uploads. | `CrewDoc` and category partials. The last two tabs appear in Crew/Edit and Query/ProfileView. |
| Crew History | Avior vessel history, other jobs, medical history and performance/appraisal history. Other jobs include vessel, type, flag, tonnage, rank, sign-on/off, engine, power, trading route, agency, principal, months aboard and reason. | `CrewHist/AviorCrewHist`, `CrewHist/Index`, `CrewEmployHist`, `CrewDoc/CrewMedicalHistPartial`, `CrewDoc/CrewPerfHistPartial` |
| Allotment | Allottee number, type, name, relationship, address, contact number, bank, account number, amount, regular, extra, emergency and total allotment. | `CrewPayroll/ViewCrewPayPartial` and `CrewPayroll`. Verify how these records relate to [Allotment](../allotment/README.md) payroll periods. |
| Beneficiary | Last, first and middle names, birth date, age, sex, relationship, address, contact number, OWWA and PhilHealth flags, contact person, relationship, address and mobile. | `CrewBackground/ViewCrewBackgroundPartial` and `CrewBackground` |
| Assignment | Rank, fleet, principal, vessel, departure, sign-on, sign-off, arrival, travel time, sea time, departure and arrival confirmations, Avior status and contract indicator. | `CrewAssignment/ViewCrewAssignment` and `CrewAssignment` |
| Contracts | Contract number, signing date, start, end, duration, status, remarks, rank, fleet, principal, vessel, linked assignment and files. | `CrewContract/ContractProcessing`, `ContractProcessingAdmin` and `CrewContract`. Compare role-specific behavior. |

## Profile access by team

Evaluate Query, Operations and Admin separately for all five tabs. A link from a particular screen does not confer permission. Resolve the signed-in account's [crew scope](../authorization/crew-scope.md), check the target record and then authorize each requested action. Apply the same checks to direct URLs, partial views, files and saves.

| Context | OLD AMS evidence | NEW AMS baseline and decisions |
| --- | --- | --- |
| Query | `Query/ProfileView` uses a personal details partial, allotment and beneficiary views and a contract viewer. It has no separate Assignment tab. Document entry appears for Processing, Training and ProcessingManager. | Query alone provides active crew read access within scope. Proposed default is read-only. Confirm Assignment visibility and sensitive fields. Additional departmental permissions need separate checks. |
| Operations | `Crew/CrewProfile` renders personal editing, assignment, contract processing, payroll and beneficiary entry controls. `Crew/CrewList` also links to Query. | Require a valid assigned fleet and respect any narrower principal boundary. Query membership cannot widen this scope. Allow edits only with the relevant grant. Confirm section-specific writes, especially payroll and contracts. |
| Admin | `Crew/CrewProfile` selects `ContractProcessingAdmin`. `Crew/CrewEditViewPartial` varies principal, vessel, Avior status and remarks controls for Admin. | Legacy Admin is not automatically SuperAdmin. Admin alone is absent from the current reader fallback. Define its record scope and correction permissions explicitly. Existing policies reserve inactive profiles, reactivation and fleet transfer for SuperAdmin. |

### Legacy differences requiring a decision

- `Query/CrewProfileViewPartial` enables editing for fleet 8. `QueryController.EditProfile` checks fleet 8 and includes employment status in the update list. Fleet membership alone should not authorize edits. Verify the Training/SPI exception separately and enforce deactivation permissions even on personal detail saves.
- The crew edit view offers employment status changes to Manager or FleetManager for ON-VACATION or NOT ASSIGNED. Confirm whether these conditions still apply in addition to the NEW AMS change policy.
- Compare `Query/CrewProfile` with `Query/ProfileView` before consolidating legacy routes. Visible controls do not establish what the server permits.

### Acceptance cases

Test Query alone, Operations alone, combined Operations and Query, Admin without grants, scoped Admin and SuperAdmin. Cover same-fleet and cross-fleet targets, excluded principals in the same fleet, empty boundaries, invalid Operations assignments and inactive crew. Compare Query with and without Training on fleet 8. Verify both rendered controls and direct requests, including attempts to change restricted fields or request another crew member's file.

## Proposed first delivery

Open read-only Personal Details from the crew list. Apply the existing profile policy on each request, including direct links and photo retrieval. Only SuperAdmins may open inactive profiles. Confirm field visibility for government identifiers and section permissions for financial, beneficiary and medical data before exposing them.

Verify authorized access, out-of-scope requests, inactive records, missing photos, unassigned crew, independent planning flags and age immediately before and on a birthday. Trace the remaining partial views and controller queries before finalizing their field lists or write permissions.

## Read-only Crew History

The four tables follow OLD AMS Views/Crew/Edit.cshtml and Views/Query/ProfileView.cshtml. The [history reader](../../AviorCrewMgt.Infrastructure/Crewing/CrewHistoryReader.cs) uses the same crew scope as the profile. The .100 schema check found 21,132 AviorHists, 3,882 CrewEmployHists, 6,268 CrewMedHists and 227 CrewPerfHists.

- Avior Vessel History combines previous contract and assignment data in one table, with expandable details. View Contract opens the shared preview directly from each row with an authorized attachment. Dates use contract start/end where present, falling back to sign-on/off. The current pair is excluded. An AviorHists snapshot can overlay a single period only if the positive legacy key matches the assignment or contract ID, the owner and vessel agree, and the start and end match with a known start. Ambiguous and unmatched snapshots remain independent. Archive-only rows grant no contract file access. Earlier contract permission rules remain unchanged.
- Other Jobs uses CrewEmployHists, ordered by sign-off date. Medical and Performance/Appraisal read CrewMedHists and CrewPerfHists separately, ordered by issue date.
- HistoryAttachment streams MedDocFiles or PerfDocFiles only through the requested history row and authorized crew. The category, record ID and file ID are checked together. The presence of nonempty content determines availability. Preview and download share the same scope. The response is private and uncached.

## Five-tab integration check on .100

An isolated Edge host exercised the MVC controllers, rendered views and profile JavaScript against the certificate-checked test database. The host supplied test identity claims and resolved actual directory memberships through the application readers. Interactive login and cookie issuance were outside the check. No changes were made to crew or account data.

- Query, SuperAdmin and fleet Operations each opened all five sections for an in-scope active crew member. The document audit request completed and all four Crew History categories opened.
- Each section denied a principal outside the selection and a crew member outside the Operations fleet. Only SuperAdmin could open the sampled inactive profile.
- The initial account display was masked. Query had no eye button and a direct reveal was denied. Admin and Operations received uncached reveal responses. Manual hiding and the 15-second timeout were verified. Missing anti-forgery tokens, mismatched instruction ownership and out-of-fleet reveal requests were rejected.
- SQL Server negotiated TLS 1.0 despite mandatory encryption and certificate validation. The server protocol warning remains open.
