# Application design

[Architecture index](../architecture.md)

## 3. Architectural style and technology

### 3.1 Architectural style

NEW AMS follows a layered modular monolith informed by Clean Architecture principles. One ASP.NET Core web application is the runtime entry point, supported by Application and Infrastructure class libraries. Business modules are grouped by feature within each project and share a SQL Server data source. The Application layer owns business rules and contracts, while the Web and Infrastructure layers handle presentation and persistence respectively.

Keep business rules independent of MVC, Razor, SQL Server access and hosting configuration. Dependencies on external capabilities are defined through application contracts and supplied through dependency injection. Preserve the existing three-project solution structure as the application grows. Significant changes to project boundaries follow the controlled flexibility policy in [Section 1](01-purpose-and-context.md#13-architectural-authority).

### 3.2 Approved technology direction

| Area | Technology or approach |
| --- | --- |
| Runtime | .NET 10 |
| Presentation | ASP.NET Core MVC, Razor views, CSS and JavaScript |
| UI framework | Bootstrap with a centralized Avior Marine design system |
| Composition | Built-in dependency injection in `Program.cs` |
| Business logic | C# services, application policies and interfaces |
| Persistence | SQL Server through `Microsoft.Data.SqlClient` and explicit SQL initially. Dapper and Entity Framework Core are approved for evaluation against a representative legacy module before any adoption. |
| Application communication | MVC requests by default, with Fetch API or selective HTMX for asynchronous interactions and partial page rendering |
| APIs and real-time updates | REST APIs where a feature requires an API contract or external integration. SignalR where a confirmed feature requires real-time communication. |
| Authentication | ASP.NET Core cookie authentication with legacy ASP.NET Identity password hash verification |
| Authorization | Application-level crew policies and ASP.NET Core SuperAdmin authorization policy |
| Tests | xUnit |
| Source control and CI | GitHub and GitHub Actions |
| Current hosting | SmarterASP hosting panel (deployment details to be confirmed) |

These are the approved standards and implementation directions. SqlClient is the current persistence implementation. Dapper, Entity Framework Core, HTMX and SignalR are potential additions subject to their stated criteria. Their inclusion here does not indicate that they are currently installed or in use.

### 3.3 Programming principles

Developers follow these principles when migrating OLD AMS functionality and implementing new features.

| Principle | Application in NEW AMS |
| --- | --- |
| Single Responsibility (SOLID) | Give each class a focused responsibility and a clear reason to change. |
| Open/Closed (SOLID) | Design appropriate extension points for predictable variations in business behavior. |
| Liskov Substitution (SOLID) | Ensure implementations honor the behavior expected by their contracts. |
| Interface Segregation (SOLID) | Define focused interfaces containing the operations their consumers need. |
| Dependency Inversion (SOLID) | Have business workflows depend on application contracts for external capabilities, with concrete implementations supplied through dependency injection. |
| Object-oriented programming (OOP) | Encapsulate state and behavior, use abstraction and polymorphism appropriately, and favor composition when it simplifies implementation. |
| Don't Repeat Yourself (DRY) | Share established business rules and proven reusable logic. |
| Keep It Simple (KISS) | Choose understandable implementations with the complexity required by the feature. |
| You Aren't Gonna Need It (YAGNI) | Introduce functionality and abstractions when supported by established requirements. |
| Separation of concerns | Keep presentation, business workflows and persistence responsibilities distinct. |

### 3.4 Business logic and dependency injection

Controllers handle routing, request binding, input validation, authentication context, service invocation and HTTP responses. Service classes coordinate business workflows and enforce the relevant application rules. Infrastructure provides database access through focused reader, writer or repository contracts. Register dependencies through ASP.NET Core dependency injection.

```mermaid
flowchart TD
    Controller[Web controller] --> ServiceContract[Application service interface]
    Service[Application service] -. implements .-> ServiceContract
    Service --> DataContract[Application data access interface]
    Repository[Infrastructure data access implementation] -. implements .-> DataContract
    Repository --> SQL[(SQL Server)]
```

Use interfaces for meaningful service and data access boundaries, particularly where an implementation depends on a database or other external capability. Small internal helpers can remain concrete classes or methods. Business validation and authorization decisions belong in application workflows and policies, including when a workflow is invoked from a background job or an API.

### 3.5 Persistence strategy

Continue using parameterized SQL through `Microsoft.Data.SqlClient` during development. Evaluate Dapper and EF Core using a representative legacy module, checking mapping compatibility with the existing schema, query behavior, transaction handling, data integrity and maintainability. Adoption requires technical justification and project lead approval.

See [data architecture and legacy compatibility](03-data-architecture.md) for schema and migration rules.

### 3.6 Frontend and application communication

Use MVC and Razor for the primary page structure. Use Bootstrap for responsive layout and UI components, supported by a centralized Avior Marine design system for colors, typography, navigation, buttons, forms, tables, modals, notifications and animations. Use JavaScript and asynchronous requests where features benefit from dynamic interactions. HTMX may be used selectively for server-rendered partial updates when suitable for the feature.

Use smooth, purposeful transitions that support navigation and feedback. Respect reduced-motion preferences and keep forms and controls usable through keyboard navigation. Preserve server-side validation and authorization for asynchronous requests as well as standard MVC requests.

Introduce REST endpoints for defined API requirements and SignalR for confirmed real-time requirements. Organize shared styles and interaction behavior centrally so that developers across modules can reuse the same visual conventions.

### 3.7 Design patterns

| Pattern or convention | Usage standard |
| --- | --- |
| Dependency Injection | Standard for composing services and their dependencies through the application's DI container. |
| Service Layer | Standard for business workflow orchestration and application rules. |
| Data access interfaces and Repository | Standard for defining and implementing meaningful persistence boundaries. Use focused readers, writers or repositories according to the operation. |
| Data Transfer Object (DTO) | Standard for explicit data contracts where a feature transfers structured data between layers. |
| ViewModel | Standard for representing the information required by MVC views and forms. |
| Strategy | Apply where interchangeable implementations of a business rule are required. |
| Factory | Apply where constructing an object requires meaningful shared logic. |
| Unit of Work | Apply when several related persistence operations must succeed or fail as one transaction. |

Use additional patterns when a feature has a specific need and the design remains consistent with the approved architectural boundaries. Evaluate changes to shared architecture through the controlled flexibility process.

## 4. Solution structure and responsibilities

### 4.1 Project structure

Retain the existing Web, Application and Infrastructure projects and the separate test project. Each application project organizes its responsibilities by business feature. Additional class libraries may be introduced when distinct responsibilities justify a new project boundary, subject to the controlled flexibility policy.

### 4.2 Folder organization

Organize business code by feature inside each project (Crewing, Recruitment, Training, Planning, Administration, Fleet Management, Allotment, Activities and Reports, as applicable). Introduce feature folders as their implementations are developed. Preserve framework conventions for MVC controllers, views and static assets.

Combine feature folders with explicitly owned cross-module services and a narrowly scoped `Shared` folder in each project where needed. Business capabilities that have a natural owner, such as retrieving crew records, remain in the owning feature and expose reusable application service contracts. Cross-cutting capabilities, such as authorization, have dedicated feature folders. General-purpose helpers and reusable components without a specific business owner belong in the appropriate project's `Shared` folder.

The following shared component rules apply across the solution:

- Maintain one authoritative implementation of each reusable business capability and expose it through its owning module's application service contracts.
- Consume other modules' business capabilities through their service interfaces, preserving the owning module's business rules and authorization boundaries.
- Maintain a `Shared` folder within each architectural layer where needed for reusable components that have a common purpose and no specific business module owner.
- Keep shared helpers focused, independently reusable and consistent with the responsibilities of their architectural layer.
- Introduce shared components when there is an established reuse requirement. Keep business-specific filtering, workflows and presentation in the relevant feature.

Example target structure (illustrative, including future folders and contracts):

```text
AviorCrewMgt.Application/
  Authorization/           # Common access policies and scope resolution
  Crewing/
    Services/              # Reusable crew retrieval and workflows
    Interfaces/            # Service and data access contracts
    DTOs/                  # Application data contracts
  Recruitment/
  Training/
  Planning/
  Administration/
  FleetManagement/
  Allotment/
  Activities/
  Reports/
  Shared/
    Services/              # General application services
    Helpers/               # Reusable application helpers
    Models/                # General application data contracts

AviorCrewMgt.Infrastructure/
  Crewing/                 # Crew SQL readers and writers
  Recruitment/
  Training/
  Shared/                  # Reusable database infrastructure

AviorCrewMgt.Web/
  Controllers/
  ViewModels/
  Views/
    Crew/
    Recruitment/
    Training/
    Shared/                # Common layouts and view components
  wwwroot/                 # Shared frontend styles, scripts and assets
```

For example, a reusable crew query service in Application can provide a scoped crew list to Crewing, Recruitment and Training. It uses the central authorization policies and a crew data access contract implemented by Infrastructure. Each consuming module may add its own business-specific filtering or presentation mapping while preserving the user's allowed crew scope. SQL-based retrieval and filtering are implemented centrally. A complete crew list is available only where the applicable authorization policy grants that access.

### 4.3 Project responsibilities

| Project | Responsibility | Key locations currently in use |
| --- | --- | --- |
| `AviorCrewMgt.Web` | HTTP requests and responses, authentication session, controllers, presentation, view models and dependency registration | `Controllers/`, `Views/`, `ViewModels/`, `Identity/`, `Crewing/`, `Authorization/`, `Program.cs` |
| `AviorCrewMgt.Application` | Business services and rules, access scope decisions, service and data access interfaces, DTOs and policy types | `Authorization/`, `Administration/` |
| `AviorCrewMgt.Infrastructure` | Database connections, legacy account lookup, data access interface implementations, SQL reads and writes, and application-owned schema scripts | `Identity/`, `Crewing/`, `Administration/` |
| `tests/AviorCrewMgt.Tests` | Automated tests for application behavior, policies and legacy compatibility | `*Tests.cs` |

Controllers receive MVC requests, validate input, obtain the authenticated identity and invoke services. Razor views render view models. `Program.cs` registers services and defines the request pipeline, including HTTPS, routing, authentication and authorization.

`LegacySignInService` and `CrewListService` currently reside in Web and directly use infrastructure readers. Infrastructure exposes internal types to Web through `InternalsVisibleTo`. As features are developed or refactored, move framework-independent business orchestration into Application services and supply their required dependencies through application contracts.

Application currently owns decisions such as which crew records an account may see, the effect of fleet assignments and principal selections, and the representation of access grants. Interfaces such as `ICrewAccessReader`, `IOperationsFleetReader` and administration reader/writer contracts provide boundaries for accessing data. Keep application policies independently testable.

Infrastructure maps database rows into records used by the application and executes transactional administration writes. Keep SQL and legacy schema details in this project. Use parameterized SQL for variable inputs and propagate cancellation tokens through asynchronous database operations.

### 4.4 Dependency rules

```mermaid
flowchart TD
    Web[AviorCrewMgt.Web] --> App[AviorCrewMgt.Application]
    Web --> Infra[AviorCrewMgt.Infrastructure]
    Infra --> App
    Infra --> DB[(SQL Server)]
    Tests[AviorCrewMgt.Tests] --> App
```

Arrows between projects indicate compile-time project references. Application has no project references to Web or Infrastructure. Infrastructure implements application contracts. Web references Application and Infrastructure to compose the runtime and invoke application services. Maintain these dependency directions and avoid circular project references or dependencies between feature services.

### 4.5 Communication between business modules

Use application service interfaces when one business module needs to invoke functionality owned by another. For example, Recruitment forwards an approved applicant through a Crewing application service that owns the receiving workflow and its business rules. The receiving service enforces applicable validation, authorization and transaction requirements. Introduce application events where a confirmed workflow requires multiple independent reactions or asynchronous processing, subject to the established architecture review process.

### 4.6 Naming conventions

Use descriptive names based on the business capability and the component's responsibility. Apply standard .NET naming conventions and follow the existing project style.

| Component | Example |
| --- | --- |
| Controller | `CrewController` |
| Service interface | `ICrewService` |
| Service implementation | `CrewService` |
| Data access interface | `ICrewRepository`, `ICrewListReader` |
| Data access implementation | `CrewRepository`, `CrewListReader`, `CrewContractWriter` |
| DTO | `CrewDetailsDto` |
| ViewModel | `CrewDetailsViewModel` |
| Test class | `CrewServiceTests` |

The names above are illustrative. Use focused service and data access names when they better describe the operation. Organize feature-specific files in consistently named feature folders and place interfaces with the application capability that owns their contracts.

## 5. Current functional modules

### 5.1 Module classification and status

System modules provide identity, authorization and configuration of access. Business modules own the operational workflows in the [intended system scope](01-purpose-and-context.md#22-intended-functional-scope). Access Administration and operational Administration have distinct responsibilities.

| Classification | Module | Current implementation status | Guide |
| --- | --- | --- | --- |
| System | Identity | Legacy sign-in and sign-out implemented | [Identity](../identity/README.md) |
| System | Authorization | Crew list scope and SuperAdmin policy implemented; additional crew access policy foundations exist | [Authorization](../authorization/README.md) |
| System | Access Administration | Membership and user/group principal scopes implemented, with group scope dependent on the database schema extension | [Access Administration](../access-administration/README.md) |
| Business | Crewing | Scoped crew list implemented; crew lifecycle workflows planned | [Crewing](../crewing/README.md) |
| Business | Recruitment | Planned | [Recruitment](../recruitment/README.md) |
| Business | Training | Planned | [Training](../training/README.md) |
| Business | Planning | Planned | [Planning](../planning/README.md) |
| Business | Administration | Planned; authorization policy foundations for reactivation and fleet transfer exist | [Administration](../administration/README.md) |
| Business | Fleet Management | Planned; existing fleet and principal records are used by access policies | [Fleet Management](../fleet-management/README.md) |
| Business | Allotment | Planned | [Allotment](../allotment/README.md) |
| Business | Activities | Planned | [Activities](../activities/README.md) |
| Business | Reports | Planned | [Reports](../reports/README.md) |

An implemented status refers to the capabilities present in the current repository. It does not establish production readiness or completion of the entire module. A planned status indicates that the business workflow is intended and has yet to be implemented in NEW AMS.

### 5.2 Module dependencies

Identity supplies the authenticated account identity. Authorization provides access policies to protected modules. Access Administration maintains the membership and scope data used by authorization. The existing crew list and access preview share the crew list resolution path.

Recruitment will forward approved applicants to Crewing for their approval. Training and Planning will reuse authorized crew retrieval. Planning and Crewing rely on fleet and principal information, which belongs to Fleet Management. Operational Administration will use the services of the business modules whose records it corrects. Confirm additional dependencies in the relevant module guide as requirements are established.

### 5.3 Module documentation standard

Maintain a dedicated documentation folder for each system and business module. Its `README.md` is the module's entry point and covers purpose, responsibilities, requirements, workflows and business rules, database dependencies, access permissions, module dependencies and implementation status. Additional feature-specific documents can be added when a module needs greater detail.

Preserve the distinction between confirmed requirements, existing implementation and open design or business questions. Update module documentation as workflows are defined or code changes. See the [module documentation index](../README.md).

## 6. Main request and data flows

This section establishes the standard execution flows for NEW AMS and records how the current authentication, crew list and access administration features operate. Apply the standard flows when implementing or refactoring business modules.

### 6.1 Standard business request flow

```mermaid
flowchart TD
    Client[Browser or API client] --> Web[Web request pipeline]
    Web --> Controller[Controller]
    Controller --> Service[Application service contract]
    Service --> Rules[Authorization and business rules]
    Rules --> Allowed{Permitted and valid?}
    Allowed -->|No| Result[Application result]
    Allowed -->|Yes| Contract[Application data access contract]
    Contract --> Infra[Infrastructure implementation]
    Infra --> SQL[(SQL Server)]
    SQL --> Infra
    Infra --> Service
    Service --> Result
    Result --> Controller
    Controller --> Response[HTTP response or Razor view]
```

1. The Web layer processes the request, authenticates the caller when required, binds input and checks endpoint-level access and input validation.
2. The controller invokes an Application service with the authenticated identity and the required application inputs.
3. The service enforces operation-specific authorization and business rules. Where a rule depends on persisted state, retrieve the necessary data through the appropriate application contract.
4. Infrastructure implements the data access contracts and executes the required SQL within the applicable access scope and transaction boundary.
5. The service returns the expected application result. The controller maps it to a view, redirect or API response as appropriate.

Server-side authorization is required for every protected operation, including asynchronous requests. For new business workflows, keep presentation and HTTP concerns within Web, business coordination within Application, and database operations within Infrastructure.

### 6.2 Authentication (current implementation)

```mermaid
sequenceDiagram
    actor User
    participant MVC as AccountController
    participant SignIn as LegacySignInService
    participant Reader as LegacyAccountReader
    participant SQL as AMS SQL Server
    User->>MVC: POST /Account/Login
    MVC->>SignIn: Verify username and password
    SignIn->>Reader: Find legacy account
    Reader->>SQL: Read account from AspNetUsers
    SQL-->>Reader: Account and password hash
    Reader-->>SignIn: Legacy account
    SignIn-->>MVC: Verification result
    alt Accepted credentials
        MVC-->>User: Issue auth cookie and redirect to home
    else Invalid credentials
        MVC-->>User: Return login form with generic error
    end
```

Successful authentication stores the account ID and username in the authentication identity. Existing password hashes are verified in their legacy format and left in place even when rehashing is recommended. See [sign-in behavior](../identity/sign-in.md).

### 6.3 Crew list (current implementation)

```mermaid
sequenceDiagram
    actor User
    participant MVC as CrewController
    participant Service as CrewListService
    participant Policy as CrewScopeResolver
    participant Reader as CrewListReader
    participant SQL as AMS SQL Server
    User->>MVC: GET /Crew
    MVC->>Service: Get list for authenticated account
    Service->>Policy: Resolve current scope
    Policy-->>Service: Effective scope or denial
    alt Access granted
        Service->>Reader: Read within effective scope
        Reader->>SQL: Execute scoped query
        SQL-->>Reader: Matching rows
        Reader-->>Service: Crew records
        Service-->>MVC: Crew list view models
        MVC-->>User: Render Razor view
    else Access denied
        Service-->>MVC: No scope
        MVC-->>User: Forbid access
    end
```

The resolver reads current access information through Infrastructure. The SQL reader applies crew filters at the database. The same scope resolution is used for the administration preview. See [crew scope](../authorization/crew-scope.md) and [crew list behavior](../crewing/crew-list.md).

### 6.4 Access administration (current implementation)

The SuperAdmin policy protects the access controller. Membership and principal updates run in transactions and recheck the acting administrator. Membership changes protect the last SuperAdmin membership. Principal updates use revision checks to detect stale changes. See [access administration](../access-administration/access.md).

### 6.5 Validation

| Validation responsibility | Owner |
| --- | --- |
| Required fields, input formats and request binding | Web input model, model binding and controller |
| Immediate feedback during user interaction | Frontend JavaScript and form controls |
| Business rules, valid state transitions and record relationships | Application services and policies |
| Operation and record-level permissions | Authorization policies and Application services |
| Persistent data integrity | Application workflows and database constraints |

Server-side validation is authoritative. Reuse existing application rules across MVC, API and background execution paths. Frontend validation improves feedback and responsiveness. Every protected write checks the actor's permission for the intended operation and target data.

### 6.6 Transactions and consistency

Treat related database changes that are required to establish one business outcome as a single transactional operation. The Application service defines the business operation and its required consistency boundary. Infrastructure implements transaction handling for the participating writes. Commit when the required changes succeed, or roll back the transaction if they fail.

Examples include crew assignment, vessel transfer, contract changes and administrative reversals. Verify business preconditions against current persisted state. Use suitable concurrency checks for operations that can be changed by another user. Return an appropriate conflict result if a submitted edit is stale.

### 6.7 Service results and error handling

Use consistent application result contracts for expected business outcomes. Application communicates the result of the operation, and Web maps it to the appropriate response. Keep application result contracts independent of HTTP response types.

| Outcome | Expected handling |
| --- | --- |
| Successful operation | Return the required result, confirmation, redirect or response data. |
| Invalid input | Return field-specific validation feedback where applicable. |
| Unauthenticated request | Require authentication; redirect browser users to login or return an authentication-required response for an API. |
| Insufficient permission | Deny the operation; use the appropriate access-denied response. |
| Business rule violation | Return a meaningful explanation suitable for the user. |
| Missing or stale record | Explain the unavailable record or conflict and require refreshed data when appropriate. |
| Unexpected application failure | Use centralized exception handling, log the technical details securely and provide a generic error to the user. |

### 6.8 Cross-module workflows

```mermaid
flowchart TD
    Applicant[Applicant record] --> Review[Recruitment review]
    Review --> Approved[Recruitment approval]
    Approved --> Handoff[Crewing application service]
    Handoff --> CrewReview[Crewing review]
    CrewReview --> CrewApproval[Crewing approval]
```

Each module owns its workflow and communicates through application service contracts. The receiving service enforces the relevant business rules, permissions and transactional requirements. This represents the planned Recruitment-to-Crewing successful path. Confirm detailed state transitions and exceptional outcomes in the [Recruitment](../recruitment/README.md) and [Crewing](../crewing/README.md) module guides.

### 6.9 Background processing

```mermaid
flowchart TD
    Scheduler[Job scheduler] --> Service[Application service]
    Service --> Rules[Business rules and job authorization]
    Rules --> Contract[Data access contract]
    Contract --> Infra[Infrastructure implementation]
    Infra --> DB[(SQL Server)]
```

Scheduled execution invokes reusable Application services independently of MVC. Use an explicitly authorized execution context appropriate to the job, and apply the same relevant business rules and data integrity checks as interactive operations. Record the outcome of the execution and design recurring operations to tolerate repeated or interrupted runs where required. The scheduler, hosting model and job-specific requirements remain pending. See [future architecture](07-future-architecture.md#12-future-architecture).
