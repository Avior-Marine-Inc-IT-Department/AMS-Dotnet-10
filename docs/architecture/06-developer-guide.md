# Developer implementation and delivery

[Architecture index](../architecture.md)

## 10. Developer implementation guide

### 10.1 Feature implementation workflow

Use the approved feature-based folder structure and shared component rules in [Section 4](02-application-design.md#4-solution-structure-and-responsibilities). Migrate legacy behavior with the approved business rules, data semantics and authorization boundaries.

| Implementation step | Developer responsibility |
| --- | --- |
| 1. Understand the requirement | Study the OLD AMS functionality, confirm intended workflows and business rules, and identify the relevant schema and user permissions. |
| 2. Identify reusable capabilities | Check existing application services, policies, data access contracts and shared components. |
| 3. Define application contracts | Establish business operations, interfaces, DTOs, validation and required data access. |
| 4. Implement business logic | Develop the Application service and policy behavior, including transaction requirements and expected outcomes. |
| 5. Implement data access | Implement SQL reads or writes in Infrastructure, preserving authorization boundaries, data integrity and legacy compatibility. |
| 6. Implement presentation | Add the Web controller, input models, view models, Razor views and approved reusable frontend components. |
| 7. Validate and document | Verify behavior through applicable automated and manual testing, update module and database documentation, and prepare the pull request. |

Confirm unresolved business and legacy-data requirements before finalizing implementation. Use [the module documentation index](../README.md) and [database documentation](../database/README.md) as feature references.

### 10.2 Implementation responsibilities and coding standards

| Implementation concern | Place it in |
| --- | --- |
| MVC endpoint, input binding, response/view selection | Web controller |
| Form and display representation | Web view model and Razor view |
| Reusable business rule and application-facing data contract | Application feature folder |
| Business workflow independent of HTTP | Application service using data contracts where appropriate |
| SQL query, database mapping, transactional persistence | Infrastructure feature folder |
| Database structure extension | Versioned Infrastructure SQL script and migration documentation |
| Dependency registration | Web composition root (`Program.cs`) |
| Policy and behavior tests | Test project |

| Coding concern | Standard |
| --- | --- |
| Classes, public members and methods | Descriptive PascalCase names reflecting their responsibilities. |
| Variables and parameters | Descriptive camelCase names. |
| Interfaces | `I` prefix and a name that communicates the capability, such as `ICrewQueryService`. |
| Asynchronous methods | `Async` suffix for methods returning asynchronous operations. |
| Formatting | Follow the repository's `.editorconfig`: UTF-8, CRLF and four-space indentation for C# and Razor. Follow the configured conventions for other file types. |
| Comments | Explain meaningful business logic, legacy constraints or design decisions where the code alone does not communicate the reason. |
| Null handling | Use nullable reference types and explicit validation. Handle legacy nulls and missing data according to the confirmed business and schema rules. |

Apply the programming principles approved in [Section 3](02-application-design.md#33-programming-principles). Split classes or methods when their responsibilities and readability justify separation. Maintain understandable implementations and reduce duplication by reusing appropriate business capabilities.

### 10.3 Dependency injection

Use constructor injection to supply application and infrastructure dependencies. Register service implementations and their interfaces through the Web composition root. Choose a lifetime that matches the service's responsibilities and dependencies.

| Service lifetime | Usage |
| --- | --- |
| Scoped | Default for business workflow and database access services that participate in a request or execution scope. |
| Transient | Lightweight independently constructed services when a separate instance per resolution is appropriate. |
| Singleton | Thread-safe application-wide services that do not depend on scoped or request-specific state. |

Background jobs must establish an appropriate execution scope when using scoped services. Avoid lifetime mismatches and circular dependencies. Manage database connections and transaction resources within their defined operation boundaries.

### 10.4 Asynchronous programming

Use asynchronous operations for database access, file I/O and network requests where supported. Propagate `CancellationToken` through controllers, application services, infrastructure and background execution where applicable. Ordinary in-memory calculations and policy evaluation can remain synchronous.

Illustrative application service contract for scoped crew retrieval:

```csharp
public interface ICrewQueryService
{
    Task<IReadOnlyList<CrewDto>> GetCrewListAsync(
        string userId,
        CancellationToken cancellationToken);
}
```

The actual contract must support the confirmed feature requirements. Enforce current authorization in the application workflow before retrieving or returning records.

### 10.5 Reusability standards

Inspect existing module contracts, authorization policies and shared components before introducing a new service or helper. Maintain one authoritative implementation of each reusable business capability with the owning module. Extend or consume the existing contract when it supports the new requirement, following the controlled flexibility policy for significant design changes.

| Requirement | Reuse location |
| --- | --- |
| Retrieve authorized crew | Crewing service contracts |
| Resolve account permissions | Authorization policies and services |
| Retrieve principals, vessels and other operational reference data | Fleet Management service contracts as implemented |
| General-purpose reusable calculations or helpers | Appropriate layer's `Shared` folder when an established reuse requirement exists |
| Shared layouts, tables, dialogs and interaction behavior | Web shared components and frontend assets |

### 10.6 Frontend development

Use the centralized Bootstrap-based Avior Marine design system defined in Section 3. Reuse common navigation, layouts, tables, pagination controls, forms, validation feedback, dialogs, notifications, loading indicators and animations.

Maintain common theme styles and shared scripts centrally. Use feature-specific Razor views, components, styles and scripts for interactions specific to a feature. Keep the interface responsive, support keyboard interaction and reduced-motion preferences, and provide feedback for loading, empty, successful and error states. Enforce server-side validation and authorization for all protected interactions, including dynamic pages and asynchronous requests.

### 10.7 Definition of done

A feature is complete for delivery when:

- Confirmed business requirements and acceptance criteria are satisfied.
- The implementation follows approved architectural boundaries, naming, coding and reuse standards.
- Server-side validation and authorization cover the operation and its affected records.
- Database changes preserve approved legacy compatibility and include the required migration and data documentation.
- Relevant automated and manual tests pass, including denied access and legacy-data edge cases where applicable.
- The module guide is current, and architectural or database documentation is updated when affected.
- The pull request has passed the required checks and received project lead approval under the [contribution guide](../../CONTRIBUTING.md).

Production deployment is a separate controlled release step, as established in [Section 9](05-deployment.md).

## 11. Testing and delivery

### 11.1 Testing strategy

Apply the test types relevant to the feature's behavior, dependencies and risk. The current xUnit test project references Application directly. Tests cover crew scope precedence, fleet assignment, principal revocation, profile and change access policies, and legacy password hash compatibility. Additional integration and browser test infrastructure is planned as required by the features being developed.

| Test type | Purpose | Example |
| --- | --- | --- |
| Unit | Verify individual application rules and policy behavior independently of infrastructure | Crew scope and permission precedence |
| Integration | Verify collaborating components, SQL behavior, schema compatibility and transactions | Persisting a crew contract or rejecting an unauthorized update |
| End-to-end | Verify a complete workflow through the application entry points | Recruitment approval followed by Crewing approval |
| Manual | Check user-facing behavior, interactions and visual quality | Forms, navigation, responsiveness and animations |
| Regression | Verify corrected defects and protect established business behavior | A revoked principal grant does not restore access unexpectedly |
| Security | Verify authentication, authorization, scope boundaries and protection of sensitive operations | A user cannot access or modify an unauthorized crew record |

### 11.2 Testing tools

| Area | Approved approach |
| --- | --- |
| Unit tests | xUnit (current test framework) |
| Integration tests | xUnit with appropriate isolated dependencies and approved test databases |
| Browser automation | Playwright when a feature requires automated browser coverage; implementation pending |
| Manual validation | Browser verification and Visual Studio debugging |
| Continuous integration | GitHub Actions |

Keep the default unit test suite independent of a live AMS database. Introduce integration and browser test infrastructure when needed, with controlled environment configuration and clearly identified dependencies.

### 11.3 Risk-based coverage and regression

Prioritize tests according to business impact, complexity, data integrity and security risk. Cover successful operations, important failure paths, access denials, legacy-data edge cases and state transitions that could cause regressions. Use coverage measurements to identify critical untested behavior and improve the suite over time. A fixed coverage percentage is not established at this stage.

For example, crew authorization tests should cover granted and denied access, invalid fleet assignments, conflicting or inherited memberships, revoked principal access, and record-level actions as applicable. Add regression tests when fixing a defect where the existing tests would not detect the same failure.

### 11.4 Test data and environments

Use synthetic or approved sanitized test data, isolated databases and repeatable fixtures for automated database tests. Ensure tests can run independently and leave their test environment in a consistent state. Production records and production credentials must not be used in automated suites. Coordinate shared test-server verification and database migration testing through the approved environment procedures.

### 11.5 Continuous integration and delivery checks

Retain the current GitHub Actions checks. The build workflow restores the solution, builds in Release and runs xUnit on pull requests targeting `main` and pushes to `main`. The secret scan runs separately. These checks execute without an AMS connection string. Developers also complete the required local build, test, formatting and relevant manual verification checks before requesting review.

```mermaid
flowchart TD
    PR[Pull request targeting main] --> Build[Release build and automated tests]
    PR --> Scan[Secret scan]
    PR --> Review[Project lead review]
    Build --> Gate{Required checks passed and approval received?}
    Scan --> Gate
    Review --> Gate
    Gate -->|Yes| Merge[Project lead squash merges]
    Gate -->|No| Fix[Resolve issues and request review again]
```

Progressively introduce formatting verification, integration tests and browser tests into CI when their infrastructure and test environments are ready. Distinguish new planned checks from those already configured. Follow [CI behavior](../engineering/ci.md) for the current workflows, failure reporting and troubleshooting.

### 11.6 Code review and merge standards

Use the established feature branch and pull request process in [CONTRIBUTING.md](../../CONTRIBUTING.md). Developers inspect their own diff, document the purpose and validation of the change, and address reviewer comments. Reviews verify:

- Confirmed requirements, architectural boundaries, SOLID principles, code readability and appropriate reuse.
- Authentication, authorization, validation and security-sensitive behavior.
- Legacy schema compatibility, database integrity, transactional behavior and required migration documentation.
- Relevant automated and manual test evidence and updates to affected module or architecture documentation.

The project lead approves and squash merges pull requests. Require passing checks for the latest revision before merge. The team prohibits direct pushes to `main`. Follow the existing contribution guide for branch names, commit messages, pull request requirements and failed checks. Production release approval and deployment remain separate from merge approval and follow [Section 9](05-deployment.md).
