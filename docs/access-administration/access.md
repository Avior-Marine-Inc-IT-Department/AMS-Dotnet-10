# Managing access

[Access Administration module guide](README.md)

The access panel requires the SuperAdmin policy. Use the users, groups, and roles sections to inspect memberships, assign or remove roles and groups, and create groups or roles. Preview a user to see the crew list under that user's effective permissions.

For user principal access, choose **restricted** to save a set of principal IDs or **inherit** to remove the individual boundary. A restricted selection with zero IDs denies crew access. Inheritance can restore access from a group or legacy role. Preview the user after revoking access.

MembershipWriter applies membership changes within a transaction, rechecks the acting administrator, and protects the last SuperAdmin membership. PrincipalScopeWriter checks the revision submitted by the form so a stale edit can be rejected. Group principal controls depend on the presence of the application-owned scope table. Coordinate its installation separately for each database.

[Access controller](../../AviorCrewMgt.Web/Controllers/AccessController.cs) · [Group scope SQL script](../../AviorCrewMgt.Infrastructure/Administration/CreateGroupPrincipalScope.sql)
