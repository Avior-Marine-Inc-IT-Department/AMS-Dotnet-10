# OLD AMS Crew Documents audit

[Crewing](README.md) · [Verified schema and data exceptions](../database/schema/crew-documents.md) · [Crew scope](../authorization/crew-scope.md)

Reviewed 2026-12-28 against the 2026-11-19 OLD AMS snapshot. This is a static review of the two profile paths and their document actions, with read-only .100 verification. No legacy action was run. Observed controls and database contents do not establish approved NEW AMS permissions. The NEW AMS read-only implementation is described below.

## Entry points and category inventory

Views/Crew/Edit.cshtml (180–386) and Views/Query/ProfileView.cshtml (80–168) invoke the same thirteen CrewDoc actions. The table follows screen order. Each action maps to Views/CrewDoc/{action}.cshtml. Lines refer to Controllers/CrewDocController.cs. Type counts include hidden choices. The expirable column counts DocTypes.Expirable flags. Refresh means that opening the partial can recalculate and persist status.

| ID | Category | Action and line | Types | Expirable | Refresh | Distinct behavior |
|---|---|---|---:|---:|---|---|
| 1 | Travel | CrewDocTravelPartial 788 | 5 | 3 | Yes | Standard row controls. Separate older add path calculates expiry for travel and visas only. |
| 2 | Visa | CrewDocVISAPartial 946 | 16 | 16 | Yes | All current types require expiry on profile entry. |
| 3 | License | CrewDocLicensePartial 1072 | 39 | 2 | Yes | Mixed expiry rules. Higher-license remarks are a separate crew workflow. |
| 4 | Flag state | CrewDocFlagStatePartial 1201 | 101 | 27 | Yes | Uses crew ownership even for flag-specific types. |
| 7 | Medical | CrewDocMedicalPartial 1327 | 22 | 8 | Yes | Vaccine selector, national medical restrictions and history transfers. |
| 5 | Mandatory training | CrewDocTrainingPartial 1453 | 42 | 1 | Yes | Training role differs from Processing for row controls. |
| 6 | Other training | CrewDocOtherTrainingPartial 1579 | 282 | 23 | Yes | Move action and restricted placeholder type 106. |
| 10 | In-house training | InhouseTrainingPartial 1705 | 7 | 1 | Yes | PDOS and anti-piracy registers, conflicting expiry logic and special move controls. |
| 11 | Other crew documents | OtherCrewDocsPartial 1882 | 62 | 4 | Yes | Move ordinary rows. Appraisal text changes available actions. |
| 9 | Company forms | CompanyFormPartial 2007 | 31 | 0 | No | Application form upload exception. Appraisal branch checks type name. |
| 8 | Principal forms | PrincipalFormPartial 2127 | 113 | 12 | No | Fleet-specific type picker. Appraisal branch checks type or number. |
| 12 | Accounting forms | AccountingFormPartial 2287 | 6 | 0 | No | Edit/delete links. Generated expense forms are a separate workflow. |
| 15 | Appraisal forms | AppraisalFormPartial 4360 | 10 | 0 | No | Ordinary rows can show move/edit/delete. Recognized appraisals show Admin edit/history controls. |

IDs 13 and 14 identify Principal Documents and Vessel Documents. They share the catalog but have no crew profile tab. Principal **forms** use ID 8. The similarly named CrewDocCompFormPartial and CrewDocPrincFormPartial are separate actions.

All lists filter by CrewID and the document's own DocCategoryID. Row fields include type name, number or description, issue and expiry dates, DaysBeforeExpired, DocStatus, AlertCount and an attachment indicator. The eye link uses WithUpload and opens ViewDocs in another tab. Selected IDs support bulk operations in several views. The highest CrewDocID is used in partials as a last-edited reference, which does not prove edit chronology.

## Access observed in OLD AMS

- The category actions have broad role lists including Admin, Manager, FleetA–G, User, Query, Accounting, Allotment, Processing, ProcessingManager, Training, Recruitment, RecruitmentTraining, pni and named principal roles. Each list receives a crew ID. These attributes alone do not establish fleet or principal ownership.
- Crew/Edit presents Add Document. Query/ProfileView shows the add control only to Processing, Training or ProcessingManager. Query/AddDocument offers categories 5, 6, 9, 10 and 11. The POST binds category and type independently. Picker restrictions alone cannot authorize a submission.
- For travel, visa, license, flag state and medical, the restricted row branch includes Accounting, Allotment, Recruitment, Query, pni, Hydra, Noatun, QAM, Yokohama, Boomsma, ProcessingManager, Processing and Training. FleetA–G membership can restore edit/delete links inside this branch. Mandatory training and other crew documents omit Training from that restriction. Other training, company and principal forms omit both Processing and Training. Bulk controls have their own exclusions, including Manager and Atria.
- In-house training disables editing for the common restricted group including ProcessingManager. The subsequent Training-or-ProcessingManager move/delete condition cannot restore ProcessingManager access through that branch. Accounting and appraisal controls lack the standard fleet override pattern. DeleteDoc has its own narrower role list. MoveToMedHist is Admin-only. MoveToPerfHist has a commented Admin attribute. ViewDocs and ViewFile do not visibly recheck crew scope in their action bodies.
- The profile offers separate printing modals. ASSIGNED and ON-BOARD enable company, principal and accounting forms. Other crew document printing also checks principal 50, 1022 or 1041. Outside those statuses the view disables company and principal printing and checks NOT ASSIGNED for accounting. Template downloads, generated authorization PDFs, expense submissions, pre-joining and HRA exports are separate from reading existing attachments (CrewDocController 2402–3784 and 4165–4358).

## Entry, validation and replacement

1. CrewController 2196–2313 excludes categories 13 and 14 and hides 10 from non-Training users. Ordinary type choices exclude 110, 111, 106, 121, 173, 1068 and 1274. Medical excludes 104, 105, 1230, 1231 and 1247. Vaccine 1002 can use VaccineLists.VaccineName as a blank document number.
2. Principal forms use type-name substring tests. Crew/getDocType maps A.VEDER to FleetD, ROLLDOCK and BOOMSMA to E, NOATUN to F, HYDRA to G, SEATRADE/TRITON, SEATRADE, IBL and YMMC to C. Both remaining name groups use FleetB, including ALASSIA, SBM, MINSHIP, GREEN, ORKIM, CSM, DAEIL, GFS, OCEANONESM, VEABOR, PROPETCO, GCE, MAK, UNIWISE, MICLYN, MEO and OML. CrewDoc/getDocType (49–111) differs, including its FleetC names. Do not infer record ownership from these strings.
3. QueryController 590–650 excludes placeholders 106, 121 and 173 for Training and also 110 and 111 for others. Training's category 9 branch accepts only 1577, which .100 assigns to category 10. That combination yields no company type on this catalog.
4. CrewController 2313–2755 and QueryController 650–874 check category, type and issue date, reject issue after expiry and require expiry for expirable types. Equal dates pass the comparison. Files are optional. Crew's ordinary upload checks declared PDF/JPEG except application form 1023. Query's upload path lacks the same filter. Crew's mobile path reads a temporary file, derives MIME from its name and removes the temporary copy. Document extraction and mobile capture are separate write-side features.
5. CrewDoc/EditDocumentPost (237–560) binds number, dates and WithUpload. Replacement removes the first Picture file and applies the 1023 exception. Query/EditDocumentPost (893–1054) has separate replacement logic. MoveDocumentPost (3841–4002) can change category and type as well as number, dates and attachment. MoveToAppraisals (4401) changes only the category to 15.

## Expiry and alert conflicts

| Path | Observed behavior |
|---|---|
| Crew and Query add | Ordinary documents with both dates use EXPIRED at zero or fewer days and VALID otherwise. Missing optional expiry yields NO EXPIRY. |
| CrewDoc/AddDocument 132–227 | Only travel and visa use the 30-day warning. Other categories default to VALID. |
| Ordinary edit and refreshing lists | Zero or fewer days gives EXPIRED, 1–30 gives TO EXPIRE, above 30 gives VALID. Lists use NO EXPIRATION when either date is missing. Edit can use NO EXPIRY. Lists set AlertCount to 1 for expired or warning rows and 0 for missing dates. The valid branch can leave an old alert in place. |
| PDOS 110 and enhanced anti-piracy 111 | Add calculates issue plus five years but stores the submitted expiry. CrewDoc edit writes the calculated date and stores days plus one. Issue year through 2016 forces EXPIRED. Later years use zero and 180 days as boundaries. Both types have Expirable false on .100. |
| In-house list and move | The list condition `type != 110 || type != 111` is always true, so the special branch is unreachable. Move includes 1397 (online Avior familiarization) and takes the ordinary 30-day path for special types with both dates before its five-year fallback. |

Subtracting server time from midnight and truncating TotalDays can classify tomorrow as expired. The four non-refreshing lists can show stale values. Resolve business date, expiry-day inclusivity, missing-date meaning, special types and warning windows before deriving new alerts. Keep stored and computed values separate. Never refresh by saving during a read.

## History, registers and deletion

- Crew add for national medical 103 can archive the highest-ID prior 103 and the latest-expiring 1247. DAAT 123 and pre-board medical 1070 also have replacement paths. In the ordinary medical view branch, 103 and 1247 receive special Admin edit/history controls. Edit checks those four types for a changed issue date and different upload length. Equal byte lengths cannot establish identical contents.
- Appraisal detection relies on APPRAISAL in the type or number, with variations across views. CrewController line 2721 selects a previous appraisal by type and text **without filtering CrewID**. It can archive and remove another person's record. CrewDoc edit also has a performance archive branch. MoveAllAppraisalsToPerfHist (4089) groups by crew and retains the latest by issue date. Never run these actions to populate a read view.
- MoveToMedHist and MoveToPerfHist (689–786) copy metadata and the first file into separate history tables and remove the current document. Medical assumes a file exists. Performance can proceed without one. Multiple saves can leave partial transfers. Cascades remove any uncopied files. History viewers use ViewMedDocs and ViewPerfDocs.
- Crew and Query add create PDOSMasterLists or EAntiPiracies entries with training date, crew, certificate and NEW HIRE or RE-HIRE status. DeleteDoc (564) removes the first matching register entry by crew for 110 or 111. There is no document foreign key to identify the exact certificate.
- All thirteen list actions accept selectedIds and can remove matching documents. The deletion query is not constrained to the displayed crew and category. DeleteSelectedDocs (2097) also removes by ID. These paths bypass the single-delete register logic. UpdateCrewDoc (3785) is a separate maintenance write.

## Read-only implementation boundary

The [Application service](../../AviorCrewMgt.Application/Crewing/CrewDocumentService.cs) and [SQL reader](../../AviorCrewMgt.Infrastructure/Crewing/CrewDocumentReader.cs) are registered in Web. The [Documents view](../../AviorCrewMgt.Web/Views/Crew/_Documents.cshtml) opens through GET /Crew/Profile/{id}?documents=true and preserves the protected crew list state. Personal Details does not load document records. The desktop category list becomes a select on narrower screens. The first populated category opens by default, falling back to Travel when all are empty. Search, status and reset operate within the selected category.

- Pass the authenticated account ID to both operations. Use the same resolved crew scope as the profile for documents, activity, previews and downloads. Training and other recognized query readers do not need a second Query role. Principal selections and Operations fleet limits still apply. An Admin name alone does not establish crew scope. The service rechecks the returned person against CrewProfileAccess on every request.
- GetForUserAsync returns null for denied or missing people. An authorized person without documents receives the category catalog and an empty document list. The reader groups by the document's own category, retains missing or mismatched type metadata and preserves repeated document types. Status, days and alerts are stored values. The list includes populated file metadata without returning payloads and does not depend on WithUpload.
- ReadFileForUserAsync requires matching crew, document and file IDs in the permitted categories. It returns false without calling the consumer for denied or missing files. Consume the stream inside the callback while the SQL reader is open. Treat names and MIME labels as untrusted. GET /Crew/Attachment/{id} requires documentId and fileId. The [response handler](../../AviorCrewMgt.Web/Crewing/DocumentResponse.cs) checks leading bytes for PDF, JPEG and PNG and rejects unsupported previews with 415. The browser loads the preview into a temporary object URL and releases it on close. Add download=true for a streamed attachment with a generated filename. Unrecognized formats use .bin. Missing or inaccessible files return 404. Responses disable caching and MIME sniffing.
- GET /Crew/DocumentAudits/{id} independently resolves the crew scope. For each category, show the latest matching CrewDoc, Query or Documents edit or CrewDoc move beside the count. Match whole document IDs against current crew records. OLD AMS logged requests before saving, so the label describes activity. Crew-level add URLs cannot establish a category. Omit unmatched categories. Only category, actor and time are returned. Never load the legacy serialized request. The .100 Audits table has no URL index, so the page requests this summary separately and cancels on section change. No audit rows are written.
- [Application tests](../../tests/AviorCrewMgt.Tests/CrewDocumentTests.cs) exercise permission changes, fleet and principal intersections, inactive records, missing access, duplicates, excluded categories and mismatched file requests. SQL checks used synthetic LocalDB files and metadata-only reads on .100.

ViewDocs (621) takes a **CrewDocID**, selects an unordered first file and handles PDF, JPEG, PNG and Excel labels. ViewFile (672) takes a **DocuFileId**, serves PDF inline and sends other files as downloads. Missing files and multiple files require explicit handling. See the [verified exceptions](../database/schema/crew-documents.md#observed-data-and-consequences).

### NEW AMS permission matrix

Confirmed for crew within the user's existing [record scope](../authorization/crew-scope.md). All 13 categories above include document details. Visibility grants no additional crew access. Operations remains fleet-limited even with Query membership. Admin and SuperAdmin are distinct.

| Role | Categories and details | Preview | Download | Edit details | Delete | Move to history |
|---|---|---|---|---|---|---|
| Query | All 13 | All 13 | All 13 | No | No | No |
| Admin | All 13 | All 13 | All 13 | Yes | Yes | Yes |
| Operations | All 13 | All 13 | All 13 | Yes | Except as listed below | No |

All three roles may view and download attachments in all 13 categories, including medical, accounting and appraisal documents, within their existing crew scope. No writes are implemented in the read-only feature.

#### Document creation and attachment management

| Role | Add documents | Upload attachments | Replace attachments | Remove attachments without deleting the document |
|---|---|---|---|---|
| Query | No | No | No | No |
| Admin | Yes | Yes | Yes | Yes |
| Operations | Yes | Yes | Yes, including protected documents | Only on unprotected documents |

Query is limited to viewing and downloading. All actions remain subject to crew scope.

#### Confirmed Operations permissions

| Document | Edit details | Delete |
|---|---|---|
| National Medical (103) | Yes | No |
| National Medical Others (1247) | Yes | No |
| DAAT (123) | Yes | Yes |
| Pre-Board Medical (1070) | Yes | Yes |
| Other medical documents | Yes | Yes |
| Appraisals in any category | Yes | No |
| PDOS (110) | Yes | Yes |
| Enhanced Anti-Piracy (111) | Yes | Yes |
| All remaining documents | Yes | Yes |

For Operations, both document deletion and standalone attachment removal are prohibited for National Medical (103), National Medical Others (1247) and appraisals in any category. These protections take precedence over any general allowance. Operations may replace attachments on protected documents. A failed replacement must preserve the original attachment.

#### Duplicate documents

Allow only one current document per crew member and document type across all 13 categories. Check CrewID and DocTypeID across current CrewDocs records on creation and any change of type, excluding the record being edited. A different document number, filing category, issue date or expiry status does not make a second current record eligible. Ignore archived records when checking for duplicates.

The [.100 audit](../database/schema/crew-documents.md#observed-data-and-consequences) found 15,469 repeated crew/type pairs. The database has no unique constraint on this pair. Keep every inherited duplicate visible and editable under the permission matrix. Allow edits that leave the existing crew/type pair unchanged. Block additions or reclassifications that create or enlarge a duplicate group. Admin is responsible for [reviewing and resolving duplicate alerts](document-alerts.md#duplicate-documents). No automatic cleanup is authorized. Records without a type still need a separate classification rule.

#### Automatic history transfers

Only Admin may manually move documents to history. For an authorized Admin or Operations update, the system automatically archives the previous record and its original attachment only when **both** the issue date changes and the attachment is replaced in the same update.

| Document | Destination when both conditions hold |
|---|---|
| National Medical (103) | Medical history |
| National Medical Others (1247) | Medical history |
| DAAT (123) | Medical history |
| Pre-Board Medical (1070) | Medical history |
| Appraisals in any category | Performance history |
| All remaining documents | No automatic transfer |

Changing only the issue date, replacing only the attachment, or making the changes in separate updates does not trigger archiving. Compare the submitted issue date with the stored date and use a successful attachment replacement as the second condition. File size alone cannot establish replacement. Preserve the prior version and save the new version atomically so a failed update leaves both the current record and history unchanged.

#### Legacy differences

The medical view's ordinary branch reserves edit and history for Admin on types 103 and 1247. A separate mixed-role fleet branch shows edit and delete before this check. The appraisal view reserves edit and history for Admin when the type or number contains APPRAISAL. Neither protected branch shows direct deletion. Company, principal and other crew document views can expose appraisal history without an active Admin check. The legacy DeleteDoc action has no equivalent type restriction.

#### Read-only acceptance checks

1. Resolve scope on every request, including counts, search and attachment access. Deny invalid fleet, empty principal selection, inactive crew outside SuperAdmin and mismatched crew/document/file IDs. Repeat after a role change.
2. Include all 13 crew categories for each role before counting or paging. Test excluded category ID 13, null type, conflicting category, duplicate type and out-of-scope records. Withhold ambiguous content if authorization cannot be established.
3. Project metadata without file bytes. Test missing or stale flags, multiple files, null content and unsupported formats. Rejoin each requested file through its document to the authorized person. Validate content before inline display. Test both preview and download for each role across all 13 categories, including denial outside crew scope.
4. Test missing dates, today, tomorrow, 30/31 and 180/181 days, 2016/2017 issues and leap-day anniversaries. Verify reads leave alerts, history, registers and attachments unchanged.
5. Keep add, replacement, move, delete, bulk maintenance, form generation and archive actions outside the read-only feature. Any future transfer must verify ownership, preserve every attachment and complete atomically.
