# Security and authorization

[Architecture index](../architecture.md)

## 8. Security and authorization boundaries

### 8.1 Authentication and request security

The approved authentication direction is to preserve compatibility with existing OLD AMS accounts while progressively strengthening account and session security. The current implementation uses legacy ASP.NET Identity password hash verification and ASP.NET Core cookie authentication.

- The `AviorCrewMgt.Auth` cookie uses `HttpOnly` and an always-secure cookie policy.
- The request pipeline redirects HTTP traffic to HTTPS and uses HSTS outside development.
- Login and logout POST actions use anti-forgery validation. Apply anti-forgery validation to new browser-based state-changing actions.
- Use the authenticated account ID for server-side authorization. Resolve current permissions from the database when performing protected operations.
- Keep connection strings, credentials and sensitive crew data out of repository files and logs.

Introduce login throttling, appropriate session expiration and invalidation controls, and multifactor authentication (MFA) as account security is enhanced. Prioritize MFA for privileged accounts and affiliated external users. Define account provisioning, deactivation, password recovery, password hash upgrades and session lifecycle requirements before changing these behaviors. The specific MFA method, timing and session settings are pending design. These approved enhancements are planned, rather than implemented capabilities of the current sign-in flow. See [Identity](../identity/README.md) and [OWASP authentication guidance](https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html).

### 8.2 Hybrid authorization model

Use role-based access control (RBAC) to establish which business modules and actions an account may access. Combine it with attribute-based access control (ABAC), using applicable resource and account attributes such as fleet, principal and crew status to restrict which records that account may access. Enforce these decisions through centrally maintained Application policies and protected server-side operations.

```mermaid
flowchart TD
    Account[Authenticated account] --> Role[Module and action permissions]
    Role --> Scope[Applicable account and resource scope]
    Scope --> Record[Target record and operation policy]
    Record --> Decision{Access permitted?}
    Decision -->|Yes| Allow[Allow operation]
    Decision -->|No| Deny[Deny operation]
```

Apply least privilege and deny access when no applicable grant exists. Verify authorization on each protected request, including direct URLs, asynchronous requests, APIs and file access. Navigation visibility reflects the account's permissions, while the relevant server-side policy enforces access. Reuse application policies in non-HTTP workflows with the appropriate authorized execution context. See [OWASP authorization guidance](https://cheatsheetseries.owasp.org/cheatsheets/Authorization_Cheat_Sheet.html).

### 8.3 Permission granularity and crew authorization

Define permissions for individual module capabilities and actions, then apply the appropriate resource scope. The following actions are representative. Each business module's permission matrix determines the actual grant and scope requirements.

| Action | Example |
| --- | --- |
| Read | View a permitted crew profile |
| Create | Register a crew member |
| Edit | Update crew information within the applicable scope |
| Approve | Approve an applicant or another permitted workflow |
| Export | Generate or download a permitted crew report |
| Administrative | Perform an authorized reversal or reactivate crew |

### 8.4 Existing crew list authorization

Crew access uses account and group membership plus fleet and principal boundaries. The current precedence is:

1. SuperAdmins can access the complete crew list.
2. Invalid Operations fleet assignments deny access. Valid assignments constrain access to that fleet.
3. Explicit individual principal selections take precedence over inherited group selections.
4. Explicit empty selections deny access. Legacy principal roles can provide a fallback boundary when no selection exists.
5. Other recognized reader roles may grant active crew access across fleets. Accounts without an applicable grant are denied.

Use the existing Application policies for new crew read or write operations. Check access to the target record on the server before returning data or performing changes. List visibility, profile visibility and permission to modify crew are separate policy concerns.

The SuperAdmin policy protects the access management panel. Privileged administrative capabilities must remain restricted to explicitly authorized accounts and operations. The detailed existing crew list rules and access permission foundations are documented in [Authorization](../authorization/README.md) and [Access Administration](../access-administration/README.md).

### 8.5 Affiliated user access

NEW AMS is intended for Avior Marine staff and authorized people affiliated with the organization. Provision access explicitly and assign the roles and record scopes appropriate to each account category.

| Account category | Intended access boundary |
| --- | --- |
| Avior Marine staff | Departmental roles, authorized operations and applicable record scope |
| Principals | Authorized crew records and explicitly assigned functions within the approved principal scope |
| Crew members | Authorized personal records and services |
| Clients | Explicitly assigned business capabilities and record access |
| SuperAdmins | Restricted privileged administrative capabilities |

The account verification and onboarding mechanisms, exact permission matrix and individual workflows for associated users remain pending. If the online recruitment form is intended for unauthenticated applicants, explicitly define its permitted anonymous submission operations and data exposure before implementing it.

### 8.6 Audit logging

Establish centralized, protected audit logging for security-relevant actions and significant business operations. At a minimum, define audit coverage for sign-in attempts, access changes, crew modifications, contract and crew change corrections, and sensitive report exports. The agreed direction requires a consistent audit event format with timestamp, actor, action, affected record identifier and outcome.

Restrict audit log access and protect records from unauthorized alteration or deletion. Exclude passwords, authentication tokens, connection strings and unnecessary personal or sensitive business data. Record appropriate identifiers and event context rather than complete sensitive record content. Audit log storage, retention, access roles, monitoring and required event coverage for additional modules must be confirmed. Current access administration logs certain changes through `ILogger`; a complete centralized audit system has yet to be implemented. See [OWASP logging guidance](https://cheatsheetseries.owasp.org/cheatsheets/Logging_Cheat_Sheet.html).

### 8.7 Data and application security standards

- Use HTTPS for application traffic and secure authentication cookies.
- Use parameterized SQL queries and validated input throughout Infrastructure and Application.
- Validate anti-forgery tokens for state-changing browser requests.
- Use least-privilege database accounts, environment-specific credentials and approved secret storage. Keep secrets out of source code, logs and deployment artifacts.
- Validate permissions and applicable record scope for file uploads, downloads and exports. Validate permitted uploaded file types, sizes and content according to the feature's requirements, and prevent user-controlled filenames or paths from determining server-side file locations.
- Enforce server-side validation and authorization independently of client-side controls. Protect sensitive crew and account data throughout retrieval, transport, storage, logging and export.

### 8.8 Security decisions pending detailed requirements

The standards above establish the approved security direction. The following design details need confirmation before their respective features are completed:

- Complete module-, action- and record-level permission matrix, including principals, crew and clients.
- Account creation, identity verification, password recovery, account deactivation and transition from legacy password hashes.
- MFA enrollment, recovery and enforcement, login throttling and session expiration and revocation settings.
- Audit event catalog, storage, protection, authorized viewers, retention and operational ownership.
- Sensitive data classification, file handling and export policies, database privilege assignments and production security configuration.
