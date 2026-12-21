# Database relationship diagrams

[Database documentation](../README.md)

**Status:** Initial logical diagrams based on current queries and the application-owned schema script. These show observed references and joins. Physical cardinalities and foreign-key constraints are pending verification unless explicitly noted.

## Account and access relationships

```mermaid
flowchart LR
    Users[AspNetUsers] ---|Id = UserId| UserRole[AspNetUserRoles]
    Roles[AspNetRoles] ---|Id = RoleId| UserRole
    Users ---|Id = UserId| UserGroup[ApplicationUserGroups]
    Groups[Groups] ---|Id = GroupId| UserGroup
    Roles ---|Id = RoleId| RoleGroup[ApplicationRoleGroups]
    Groups ---|Id = GroupId| RoleGroup
    Users ---|Id = User_Id| Claims[AspNetUserClaims]
    Groups -->|Declared foreign key| GroupScope[AviorCrewGroupPrincipalScope]
    GroupScope -.->|Principal IDs in JSON| Principals[Principals]
    Claims -.->|Individual principal boundary values| Principals
```

Group and user principal references in JSON or claim values are interpreted and validated by the application. The group-scope DDL explicitly declares `GroupId` as a primary key and a foreign key to `Groups(Id)` with cascading deletion. The other links are observed relationships in the access queries.

Source: [access directory SQL](../../../AviorCrewMgt.Infrastructure/Administration/AccessDirectoryReader.cs) and [group-scope DDL](../../../AviorCrewMgt.Infrastructure/Administration/CreateGroupPrincipalScope.sql).

## Crew, assignment and fleet relationships

```mermaid
flowchart LR
    People[People] -->|ID = CrewID| Contracts[CrewContracts]
    Contracts -->|CrewAssignmentID and CrewID| Assignments[CrewAssignments]
    Contracts -.->|PrincipalID| Principals[Principals]
    People -.->|Current PrincipalID| Principals
    People -.->|FleetID| Fleets[Fleets]
    Principals -->|FleetID| Fleets
```

The current crew list uses the crew ID, assignment identifiers and dated sign-on/sign-off events to resolve a historical principal when crew are neither ON-BOARD nor ASSIGNED. Fleet and principal identifiers also determine permitted scope. See [crew list SQL](../../../AviorCrewMgt.Infrastructure/Crewing/CrewListReader.cs) and [reference data query](../../../AviorCrewMgt.Infrastructure/Administration/AccessDirectoryReader.cs).

## Physical entity relationship diagrams

Replace or supplement logical views with verified physical ERDs after the schema baseline is captured. Record actual primary keys, foreign keys, cardinalities and nullability. Organize detailed diagrams by module as the verified schema expands.
