# Shared write operations for crew maintenance

**Foundation implemented, deployment pending.** The [Personal Details audit](../crewing/personal-details-edit-audit.md) informs the first command, `ChangeAddress` (address and city). The remaining design describes future work. MVC routes and services are registered. The audit viewer remains pending.

## Implemented boundary

`PersonalDetailsService` supports an edit projection, individual government identifier reveal, Admin review of broken service links and five separate save operations. PersonalDetails handles identity, contact, identifiers, crew status and availability. Employment, Placement, Remark and Photo each require their own request. Omitted fields stay unchanged. Explicit null clears only permitted optional fields. Planning flags, generated AMS numbers and history corrections have no input keys. The original address command remains available. PersonalDetailsController exposes the five save operations. Broken link review remains a service method.

- The edit projection omits government values. Query, Admin and Operations can reveal a single number within scope. Training alone needs Fleet 8. Inputs accept digits only for government numbers. Non-Admin email or phone edits require both resulting values. Duplicate SRN and SeaCrew warnings include inactive rows and return no matching identities.
- Rank and fleet propagate only to one matching, undated NO CONTRACT placeholder and one unused assignment with matching original placement. Inconsistent links stop the update. A transfer with a single retained contract for a different fleet sets NEW CREW. Completed and historical rows stay untouched.
- New NRE evidence uses the person's stored placement IDs and corresponding names rather than guessing from historical text. Removal preserves evidence. A later ordinary save enforces deactivation. No automatic reactivation or Inactive bit synchronization occurs.
- Photo replacement compares the previous type-1 file key and SHA-256 content digest under lock. Multiple pictures block replacement. The initial limits are 5 MiB per input and output and 4096 pixels per dimension. SkiaSharp decodes JPEG or PNG and writes a fresh PNG. Runtime verification used Windows LocalDB only.

The service checks current access inside the SQL transaction before checking a retry receipt or comparing row versions. Only an applied change creates a durable event. It records actor, crew, operation, time, changed field names, both versions and a keyed request fingerprint. Reusing an operation ID with a different payload returns a conflict. Activity logging records outcomes without addresses. An existing NRE remark requires deactivation authority when employment is still active. The separate Inactive flag stays untouched.

Run `dotnet test AviorCrewMgt.slnx -c Release` and, on Windows with LocalDB, `dotnet run --project tests/CrewWriteSmoke -c Release`. The latter creates and drops a synthetic database. It does not verify a deployed catalog.

Before enabling writes, verify the identity and crew schema on the same connection, including `dbo.AviorCrewGroupPrincipalScope` and `People.RowVersion`. Review and apply [002_CrewWriteAudit.sql](../../AviorCrewMgt.Infrastructure/Database/Migrations/002_CrewWriteAudit.sql) once. Grant the runtime only SELECT and INSERT on the audit table. Supply `CrewWrites:ReceiptKey` as a stable Base64 secret encoding 32 random bytes across all instances. Changing it invalidates existing retry matches. Disable the writer during rollback and preserve audit rows and the key.

## Boundaries

| Owner | Responsibility |
|---|---|
| MVC | Render only permitted controls. Use authenticated POST, anti-forgery protection, no-store responses, input limits and a typed form per operation. Derive actor from authenticated identity. Use the route for target identity, reject conflicting IDs and reject unexpected business fields. Never accept a role, original record or actor from the client as authority. |
| Application | Define commands, normalize input, validate business rules, decide operation and field permissions, calculate changes and produce typed outcomes. Evaluate the same policy for the edit screen and again against fresh state on save. The form is an aid to the user, not the authorization boundary. |
| Infrastructure | Implement feature-specific repositories with Microsoft.Data.SqlClient, typed parameters and fixed SQL. Own the connection, transaction, protected reads, affected-row checks and durable audit append. Pass cancellation tokens. No database types in Application contracts. |
| Other modules | Planning owns operational transitions. Crewing owns profile maintenance. Access Administration owns grants. Changes crossing these boundaries use explicit application operations. The confirmed NRE transition is an explicit server-side rule. A profile save has no implied permission to edit assignments, contracts, login identity or payroll. |

Reuse the transactional authorization precedent in [MembershipWriter](../../AviorCrewMgt.Infrastructure/Administration/MembershipWriter.cs). Its SuperAdmins check alone does not implement scoped crew edits. Use a common transaction runner and audit writer with small operation-specific handlers. Do not expose a generic table or column update endpoint.

## Command and result contracts

An edit read returns a permitted field projection, allowed operations and an opaque expected version. A submission carries a unique operation ID, target ID, expected version, typed changed values, and any required reason and requester reference. Keep actor and correlation ID in trusted server context. Distinguish unchanged, explicit clear and replacement. Reject an omitted required field in a replacement command. Never translate disabled controls, masking characters or a missing browser checkbox into implicit clears.

| Example command | Allowed scope of work once approved |
|---|---|
| ChangeContactDetails | Address, city, email and contact number. Preserve email verification and registration approval when email changes. |
| CorrectIdentity | Approved name, birth and identity fields. Recheck status, duplicate policy and protected identifiers. Apply the [confirmed government identifier permissions](../crewing/personal-details-edit-audit.md#confirmed-editing-rules) separately from contact edits and bank account reveal. |
| ReplaceProfilePhoto | Exactly one authorized person's type-1 picture, with prior picture identity and expected state. |
| AddCrewRemark | Append a remark and update the current summary atomically. NRE removal is Admin-only and never reactivates employment. A subsequent Personal Details save with NRE still current deactivates employment without synchronizing Inactive. |
| ChangeEmployment, TransferFleet, CorrectPlacement | Separate explicit operations under CrewChangeAccess and the relevant business policies. Validate source and destination authority. Always exclude completed contracts and historical assignments from automatic updates. Require a separate Admin correction with reason, requester, editor and audited before/after values. |
| Planning operations | Require operational permission and workflow state. Admin correction rights alone cannot run a planning operation. |

Outcomes are Applied (new version and event ID), Unchanged, Invalid (safe field errors), Unavailable, Conflict or Failed (correlation ID). Never return a raw SQL exception, a current sensitive record or conflicting owner's identity. Use 400 for malformed requests, 404 for missing or inaccessible targets, 403 for forbidden actions on already visible records, 409 for stale state and a validation response for invalid values. Redirect after successful MVC submission. Return a fresh edit projection only after checking current access.

## Transaction sequence

1. Resolve preliminary scope and operation rights. Validate shape, allowed field names and maximum lengths. Parse dates explicitly and preserve identifier strings. Decode and validate candidate images before acquiring database locks. Avoid long transactions around uploads, rendering or user confirmation.
2. Start a short transaction using a single connection. Use serializable protection for decisions relying on absence or membership ranges, with indexed access and a consistent lock order. Re-read actor membership, Operations fleet, individual or inherited principal restrictions and applicable grants within that transaction. Use the same effective-principal semantics as CrewScopeSql. Existing independent read connections cannot establish this commit-time guarantee.
3. Load the person with update protection and required dependent keys in deterministic order. Check the actual owner, active state, current placement, movement status and permissions before returning any conflict information. Evaluate [ActiveCrewGrant](../../AviorCrewMgt.Application/Authorization/ActiveCrewGrant.cs) with Edit and the account boundary, then apply field and workflow restrictions. Query visibility never grants edit. Invalid fleet assignments, empty restrictions and unknown operations fail closed. Recheck [CrewChangeAccess](../../AviorCrewMgt.Application/Authorization/CrewChangeAccess.cs) for employment or transfer commands. An inactive profile read is not an edit grant.
4. Check the operation ID for an authorized retry. Match actor, operation, target and protected request fingerprint. Return the recorded receipt only for the same command. Reject reuse with a different payload. Compare the expected version, validate references and any duplicate rule, and compute the normalized field diff. An empty diff produces Unchanged without an UPDATE or a successful-change event.
5. Apply only the handler's approved columns with owner and concurrency predicates. Require the expected row count and capture the resulting version. Verify any dependent mutation in the same transaction. Append the protected success event and retry receipt before commit. Failure of either must roll back all business changes.
6. Commit once. For a transient failure before commit, roll back and retry only a bounded, idempotent operation. If the commit outcome is uncertain, check the operation receipt before retrying. Do not resend mail, generate contracts or call external systems inside the transaction. Future external work needs a durable post-commit delivery mechanism.
7. On rejection or rollback, record a sanitized outcome separately. Do not retain a success event for rolled-back work. Reauthorize on refresh. UI conflict handling preserves only safe draft fields and offers a fresh comparison without silently overwriting another user's edit.

### Concurrency and ownership

The [.100 check](../database/schema/personal-details-edit.md) confirmed an eight-byte People.RowVersion. Send the original token as Base64 in the edit form. Reject malformed or missing tokens. Treat the token solely as a concurrency condition. A contact-only SQL shape, illustrative and never executed in this audit, follows.

```sql
UPDATE dbo.People
SET Address = @address, City = @city
OUTPUT inserted.RowVersion
WHERE ID = @crewId AND RowVersion = @expectedVersion;
```

Bind @expectedVersion as binary(8) and both strings as nvarchar(95). This example assumes both address fields are intentionally replaced and authorization has already been checked under the same transaction. Zero returned rows means no successful update. Do not treat OUTPUT as proof of commit.

A parent rowversion does not detect independent child changes. For photos compare the original picture key and protected content version under the PersonID and FileType predicate. Protect the empty set on insert. Resolve duplicate pictures explicitly. Validate actual JPEG/PNG decoding, dimensions and configured size limits, strip unsafe metadata, generate safe names and record only safe file metadata. Other child commands need their own version or comparison of the original state under lock. Cross-check crew ownership on both sides of assignment and contract joins. A legacy history number is insufficient.

## Audit and recovery

Proposed durable event data includes event and operation IDs, UTC time, actor ID, requester ID when required, operation, target type and key, crew ID, reason when required, outcome, correlation ID, changed field names and permitted before/after values. Use an append-only application permission model, a unique operation key and subject/time lookup. Restrict audit readers by feature. Contract corrections retain the confirmed actor, requester, reason, prior and new values with Admin-only audit visibility. Beneficiary audit access must still respect crew scope and bank restrictions.

For Personal Details, retain sanitized request activity for scoped Admin and Operations viewers. Contract-specific correction evidence is not mandatory on routine profile edits. Preserve the independent audit permissions of each feature.

Separate sensitive evidence from routine logs and ordinary audit views. Record change indicators for restricted fields unless exact retention is explicitly required and approved with protected storage and access controls. Never log request bodies, cookies, secrets, image blobs or full account or government numbers. Application logs support diagnosis and cannot replace the transaction record. Do not reuse legacy Audits.Data for raw submissions. Storage schema, retention, reader roles and recovery procedures require review before deploying any additive migration under the [migration standard](03-data-architecture.md#73-versioned-sql-migrations).

A failed transaction rolls back. Reversing a committed change requires a separately authorized correction against the latest version, linked to the prior event. Never delete the original evidence. Disabling the write endpoint should leave all read-only views usable.

## Implementation and acceptance sequence

1. Apply the [confirmed maintenance rules](../crewing/personal-details-edit-audit.md#confirmed-maintenance-rules) and choose the first permitted fields. A narrow address/city command can exercise the architecture without coupling to Planning or verification.
2. Implement and unit-test field policies, command validation and outcomes. Prepare the reviewed audit migration and transaction runner on an isolated copy. Test least-privilege execution, rollback and receipt recovery there before enabling a shared environment.
3. Exercise two independent editors against the same version. Exactly one conflicting save may succeed. Test a revoked grant, changed principal, inactive transition, another crew's ID, missing anti-forgery token, an unapproved posted field and a duplicate operation ID. Confirm no unauthorized changes or sensitive responses.
4. Force a failure after each write and before commit. Check person, dependent records, audit and receipt together. Test no-op saves, null legacy data, duplicate identifiers, delayed retries, mixed-owner links and photo replacement races.
5. Verify that GET, cancel, validation errors and rejected saves leave business rows unchanged. A successful contact edit must not change assignment, contract, fleet, rank, remarks, planning flags or employment except for the confirmed NRE employment transition. Test NRE before deciding that a submission has no changes. Confirm mobile and desktop behavior and check sanitized logs before rollout.
