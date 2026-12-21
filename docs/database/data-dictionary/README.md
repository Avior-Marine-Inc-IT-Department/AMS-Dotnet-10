# Data dictionary

[Database documentation](../README.md)

**Status:** Initial field inventory derived from current SQL and application code. Legacy column definitions and constraints require live schema verification. The application-owned extension's declared types are included below.

## Identity and access

| Object | Fields referenced by code | Meaning in current NEW AMS implementation |
| --- | --- | --- |
| `AspNetUsers` | `Id`, `UserName`, `PasswordHash` | Account identity, login name and legacy password verifier |
| `AspNetRoles` | `Id`, `Name` | Role identifier and name |
| `AspNetUserRoles` | `UserId`, `RoleId` | User-role association |
| `Groups` | `Id`, `Name` | Group identifier and name |
| `ApplicationUserGroups` | `UserId`, `GroupId` | User-group membership |
| `ApplicationRoleGroups` | `GroupId`, `RoleId` | Group-role association |
| `AspNetUserClaims` | `User_Id`, `ClaimType`, `ClaimValue` | Account claim data, including the application's individual principal boundary and direct-role marker |

The `AviorCrewMgt.PrincipalBoundary` claim type represents individual principal restrictions. A `restricted` marker with no selected principal IDs represents an explicit empty restriction. Principal selection values are registry IDs. Absence of an individual selection allows evaluation of inheritance and legacy fallback rules. See [crew scope](../../authorization/crew-scope.md).

## Crewing and reference data

| Object | Fields referenced by code | Meaning in current NEW AMS implementation |
| --- | --- | --- |
| `People` | `ID`, `LastName`, `FirstName`, `MiddleName` | Crew record identity and display name |
| `People` | `FleetID`, `PrincipalID` | Assigned fleet and current principal used in access evaluation |
| `People` | `EmploymentStatus` | Active employment classification; current crew queries use `ACTIVE` for active records |
| `People` | `AviorStatus` | Assignment status; `ON-BOARD` and `ASSIGNED` use the current principal |
| `CrewContracts` | `CrewID`, `CrewAssignmentID`, `CrewContractID`, `PrincipalID` | Contract identifiers and linked crew, assignment and principal used in historical principal resolution |
| `CrewAssignments` | `CrewID`, `CrewAssignmentID`, `SignOnDate`, `SignOffDate` | Assignment reference and dated events used to identify the latest qualifying principal |
| `Fleets` | `FleetID`, `FleetCode` | Fleet identifier and code used to map Operations group assignments |
| `Principals` | `PrincipalID`, `PrincipalName`, `FleetID`, `Status` | Principal registry identity, display name, associated fleet and displayed status |

See [crew list behavior](../../crewing/crew-list.md) for status and contract selection rules. These field descriptions reflect current code use; confirm complete value sets and definitions with legacy schema and business requirements.

## Application-owned group scope extension

The following field definitions are declared in [CreateGroupPrincipalScope.sql](../../../AviorCrewMgt.Infrastructure/Administration/CreateGroupPrincipalScope.sql). Actual installation and definition in each environment require verification.

| Field | SQL type | Nullable | Meaning and constraints |
| --- | --- | --- | --- |
| `GroupId` | `int` | No | Primary key and foreign key to `dbo.Groups(Id)` with `ON DELETE CASCADE` |
| `PrincipalIds` | `nvarchar(max)` | No | JSON-serialized principal ID array used by the application; the writer checks that selected IDs exist |

## Standard for verified field definitions

As the module schema is verified, extend the dictionary to include schema and table name, exact column name, SQL type and length or precision, nullability, defaults, key and relationship information, valid value definitions, business meaning, logical owner, and sensitivity classification where applicable. Record the verification source and date.

Include field definitions and synthetic examples. Keep credentials, password hash values and actual personal or production records out of the documentation.
