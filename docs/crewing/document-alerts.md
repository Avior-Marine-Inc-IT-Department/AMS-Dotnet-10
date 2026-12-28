# Crew document alerts

[Crewing](README.md) · [Permissions and duplicate rules](crew-documents-audit.md#new-ams-permission-matrix) · [Database findings](../database/schema/crew-documents.md#observed-data-and-consequences)

**Status** — Documented for incremental implementation. Retain the OLD AMS alert workflow and add Duplicate Documents. No alerts, jobs, data changes or permissions are deployed by this document.

## OLD AMS workflow

Source review of the 2026-11-19 snapshot. The following paths describe legacy behavior.

- **Fleet view.** Views/Shared/_Layout.cshtml opens **Notification Alerts → Today's Alerts** for authenticated non-Manager users. AlertController.FleetAlertView resolves the fleet and counts active crew records. Views/Alert/FleetAlertView.cshtml has separate Recruitment handling and hides the standard crew and document sections for pni. Crew alerts cover embarkation, disembarkation, overdue sign-off, previous months' assignments and availability.
- **Management view.** ManagementController and Views/Management/Index.cshtml show document counts across active crew. These legacy audiences do not override NEW AMS crew scope.
- **Details.** Selecting a document count opens the corresponding DocAlert list. The fleet path supports category, surname and type search, sorting and pages of ten. Views/Alert/DocAlert.cshtml links to the file, document edit and crew profile. AlertController.GoToCrew opens Documents. In NEW AMS, apply crew scope before counting, searching and paging. Recheck scope and action permissions on every destination.

| Legacy alert | Source condition | Detail path |
|---|---|---|
| Expired documents | DocStatus = EXPIRED | DocAlert 1 |
| Near expiration | DocStatus = TO EXPIRE | DocAlert 2 |
| Expiring documents in 30 days | DaysBeforeExpired equals exactly 30 | DocAlert 3 |
| Documents without upload | WithUpload is false | DocAlert 4 |
| No uploaded contract | Latest assigned or onboard assignment checked for WithContract = false | Fleet NoContracts |

The first four counts represent documents. A document can appear in more than one list. The contract count comes from assignments. The stored upload flag sometimes disagrees with file presence on .100. Preserve the distinction when reconciling totals.

### Refresh and crew totals

The Admin menu links Update Documents to DailyJobsController.NewUpdateExpiry. This action saves calculated status and alert fields. Its always-true type comparison skips the special PDOS and anti-piracy branch, and the ordinary valid branch can retain an old flag. Some profile lists also save during display. See [expiry conflicts](crew-documents-audit.md#expiry-and-alert-conflicts). A menu action does not establish a scheduled refresh interval.

OLD AMS CrewController aggregates flagged documents using AlertCount. NEW AMS CrewListReader displays, filters and sorts by the stored People.TotalAlert. Keep reads free of writes. Do not repurpose expiry flags or change crew totals to introduce duplicate review.

## Duplicate Documents

**Confirmed rule.** Admin owns resolution. Every existing duplicate remains visible within crew scope. Query can view and download. Admin and Operations can edit details under the existing matrix. The alert grants no extra delete, attachment removal or history permissions. No row is automatically selected as the survivor, hidden, deleted or archived.

**Planned alert behavior.** Use the existing count-to-list workflow for Admin review. Count one issue per authorized CrewID and DocTypeID pair with more than one current CrewDocs row across categories. Include expired current rows, exclude archived history and count before joining attachments. Do not group unrelated missing type IDs together. The 15,469 pairs observed on .100 are a database-wide baseline, not a fixed user-visible count.

Open a group to inspect all its records and attachments under normal permissions. Re-evaluate after authorized changes. A group remains flagged while two or more current rows exist and clears when at most one remains. Editing an inherited duplicate without changing its crew/type pair must succeed under normal edit rules. Reject any new duplicate, including a type change into an occupied pair.

## Incremental verification

Each item can be implemented and checked separately.

- [ ] Restore the scoped alert summary and navigation. Verify that counts and detail lists agree for users with different fleets and principal selections.
- [ ] Restore each legacy document filter individually. Test overlap, exactly 30 days, missing uploads and the separate contract source.
- [ ] Add duplicate review. Three current rows of one type for one crew member produce one issue and three visible records. Additional files or history rows do not increase the count.
- [ ] Verify resolution and prevention with the write features. Going from three records to two keeps the alert. Going from two to one clears it. Verify protected documents, unchanged-pair edits and concurrent submissions.
