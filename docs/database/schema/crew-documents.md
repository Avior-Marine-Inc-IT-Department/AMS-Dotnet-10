# Crew Documents database verification

[Legacy workflow audit](../../crewing/crew-documents-audit.md) · [Reproducible SQL](verify-crew-documents.sql) · [Profile baseline](crew-profile.md)

Verified on 2026-12-28 against the shared .100 test database, SQL Server 12.0.4100.1, compatibility 120, with VIEW DEFINITION. The local runner checked the .100 target and required encryption with the configured certificate pin and TrustServerCertificate disabled. The server negotiated legacy TLS 1.0. No configuration was changed.

Run the linked SELECT batch only on the test connection after confirming the target. It returns catalog metadata, category and selected type labels, and aggregate counts. DATALENGTH checks file presence without returning content. No person identifiers, document numbers, filenames or file bytes are returned. Counts are a point-in-time observation across separate statements. The batch does not repair data.

## Relationships

All eleven audited tables have a single integer identity primary key, no additional unique index and no table trigger. All eleven outgoing foreign keys below are enabled, trusted and individually indexed with nonunique indexes. A question mark denotes a nullable column. Delete behavior describes deleting the referenced parent.

| Table | Primary key | Foreign keys | Delete behavior |
|---|---|---|---|
| DocCategories | DocCategoryID | None | — |
| DocTypes | DocTypeID | DocCategoryID? → DocCategories.DocCategoryID | No action |
| CrewDocs | CrewDocID | CrewID? → People.ID, DocCategoryID? → DocCategories.DocCategoryID, DocTypeID? → DocTypes.DocTypeID | No action |
| DocuFiles | DocuFileId | CrewDocID → CrewDocs.CrewDocID | Cascade |
| CrewMedHists | CrewMedHistID | CrewID? → People.ID | No action |
| MedDocFiles | MedDocFileId | CrewMedHistID → CrewMedHists.CrewMedHistID | Cascade |
| CrewPerfHists | CrewPerfHistID | CrewID? → People.ID | No action |
| PerfDocFiles | PerfDocFileId | CrewPerfHistID → CrewPerfHists.CrewPerfHistID | Cascade |
| PDOSMasterLists | PDOSid | CrewID → People.ID | Cascade |
| EAntiPiracies | EAPid | CrewID? → People.ID | No action |
| VaccineLists | VaccineListID | None, even though DocTypeID is required | — |

PrincipalDocs, VesselDocs and DocNames each also reference DocCategories and DocTypes through separate foreign keys. The shared catalog spans several modules. No composite key checks that a document's category agrees with its type. Neither history table nor training register references CrewDocID.

## Field contract

- Category and type names are nullable nvarchar(max). DocTypes.Expirable is a required bit. The four current document tables match the column types, nullability and keys in the [EF6 baseline](verify-crew-profile.sql).
- CrewDocs has nullable nvarchar(max) DocNumber and DocStatus, nullable date IssueDate and Expiration, required int DaysBeforeExpired, DaystoExpire and AlertCount, and required bit WithUpload and Selected. The two day fields are distinct. Use CrewDocID as the row key.
- All three file tables have nullable FileName nvarchar(255), ContentType nvarchar(100) and Content varbinary(max), plus required FileType int. Each parent may have zero to many files. FileType 1 occurs on PDFs as well as images. The legacy enum assigns 2 to both Photo and Document.
- History stores nullable MedType or PerfType text, DocNumber, IssueDate, Expiration and Remarks plus required WithUpload. It does not retain a relational type key. Registers store nullable TrainingDate, CrewName, Status and CertNo. VaccineName is nullable. The SQL gives all register fields and lengths in bytes.

## Observed data and consequences

| Test observation | Read implication |
|---|---|
| 226,391 CrewDocs, all with a crew ID. One belongs to category 13, none to 14. | Explicitly allow IDs 1–12 and 15. Exclude unowned records even if none occurred. |
| 736 types in the 13 crew categories, 97 marked expirable. 74 documents lack a type and 1,651 disagree with the type's category. | Use the document category for legacy grouping. Preserve missing types with a left join. Apply restrictive access checks before exposing ambiguous rows, including search and counts. |
| 15,469 crew/type pairs have multiple records. | Preserve distinct records. A latest-only query would hide data. |
| Nine documents have multiple files, all in category 10. 246 flagged uploads have no populated file. Eight unflagged documents have content. | Count populated files independently. Never infer permission from WithUpload. Avoid a file join that multiplies document totals. |
| 13 rows have expiration without issue date. | Preserve both dates independently. Missing issue date does not prove no expiry. |
| 225,871 files, none empty. Declared types comprise 216,318 PDFs, 8,797 JPEGs, 471 PNGs, 117 Excel files and 168 other or unknown. | These are stored MIME labels only. Actual formats, integrity and renderability were not tested. |

The database cannot enforce one attachment, a valid MIME label, matching category and type, or a correct history transfer. Cascading deletion makes copying just the first file before deleting a document unsafe.
