# Deployment and environments

[Architecture index](../architecture.md)

## 9. Deployment and environments

### 9.1 Environment separation

Maintain separate logical environments for development, testing, staging and production. Isolate the configuration and approved data of each environment. Establish dedicated staging resources before production release.

| Environment | Purpose and database role | Current status |
| --- | --- | --- |
| Development | Individual work and debugging using the .NET 10 SDK, Web startup project and an approved isolated database or coordinated test access | Local development configured; isolated database provisioning pending |
| Testing | Shared functional and integration testing, using SQL Server ending in `.100` | Existing main test server; web test configuration to be confirmed |
| Staging | Verify approved candidate releases and migrations in a production-like configuration using approved staging data | Hosting and database provisioning pending |
| Production | Operational use by authorized AMS users, with designated production data and configuration | SQL Server ending in `.200` is OLD AMS production; NEW AMS final hosting and production database pending |

The production use of NEW AMS begins after the complete system cutover. See [Data Architecture](03-data-architecture.md#77-production-cutover) for the approved transition direction and pending database selection.

### 9.2 Hosting infrastructure

Continue using SmarterASP as the current web hosting platform during development and testing. Evaluate the final production hosting decision against the application’s runtime and publishing compatibility, database connectivity, security controls, hosting and background job capabilities, availability and operational support.

The exact publishing mechanism, hosting topology, network connectivity, TLS configuration and staging arrangement remain to be verified. No final production hosting arrangement has been selected.

### 9.3 Hybrid deployment strategy

Adopt a hybrid deployment process. Use automated continuous integration checks for application changes and prepare versioned releases with traceable build output. Deploy release candidates to staging for validation, then deploy approved versions to production through a controlled deployment procedure. Initially this may involve the current hosting panel. Evaluate further deployment automation when hosting capabilities and release controls are confirmed.

```mermaid
flowchart TD
    Developer[Developer feature branch] --> PR[Pull request and review]
    PR --> CI[Automated build, tests and secret scan]
    CI --> Merge[Approved merge]
    Merge --> Release[Versioned release artifact]
    Release --> Staging[Staging deployment and verification]
    Staging --> Approval{Production release approved?}
    Approval -->|Yes| Production[Production deployment]
    Approval -->|No| Revision[Resolve release issues]
    Production --> Verify[Post-deployment verification]
```

**Current CI:** GitHub Actions runs restore, Release build and xUnit tests on a Linux runner without an AMS connection string. A separate secret scan is in use. The release artifact publishing, staging deployment and production deployment workflows remain to be established. [CI documentation](../engineering/ci.md) and [contribution guide](../../CONTRIBUTING.md) describe current build checks and merge approval.

### 9.4 Environment configuration

Use .NET environment configuration and environment-specific settings for application URLs, logging, authentication, feature availability and background job configuration. The database is selected through `ConnectionStrings:DefaultConnection`. Local credentials are stored through .NET user secrets. Shared and production credentials come from approved environment configuration or secret storage and are restricted to authorized deployment personnel.

Ensure the selected release has the correct environment settings and database destination before deployment. Keep secrets outside source control and compiled release artifacts. See [local setup and configuration](../../README.md#4-configuration-and-secrets).

### 9.5 Release versioning and traceability

Use semantic release versions (`MAJOR.MINOR.PATCH`, such as `1.2.3`) combined with the source Git commit identifier. Increment the version according to the nature of the release, accounting for significant compatibility changes, backward-compatible capabilities and fixes. Associate each release with the source commit, build or artifact identifier, approved change list, required database migration versions, deployment date and target environment.

Deploy the verified release artifact through staging and production so that the deployed version can be traced to the tested source. The artifact publishing and release tagging mechanisms are pending implementation.

### 9.6 Production release and recovery procedure

Use the following release sequence:

1. Complete the required local and CI build, automated tests, reviews and applicable security checks.
2. Prepare the versioned release artifact and review its configuration and required database migrations.
3. Deploy the release candidate to staging and verify key user workflows, permissions, data access and applicable migration behavior.
4. Confirm production database backup availability, approved migration scripts, execution order, data recovery procedure and rollback prerequisites.
5. Obtain production release approval from the responsible project lead or designated operational owner.
6. Deploy the approved application and database changes in the reviewed order, recording the deployed version and outcome.
7. Verify critical operational workflows and application health after deployment. Review relevant errors, authentication behavior and data connectivity.
8. If release acceptance fails, follow the reviewed rollback or recovery plan, including restoration of the prior application version and database recovery when necessary. Confirm compatibility between the application version and the database state before restoring service.

The first production release additionally requires a complete cutover from OLD AMS with defined acceptance criteria, data reconciliation and an agreed recovery window. The exact steps, access owners, rollback method, backup and recovery objectives remain pending.
