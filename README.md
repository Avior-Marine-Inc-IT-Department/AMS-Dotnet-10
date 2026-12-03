# AviorCrewMgt

AviorCrewMgt is the .NET 10 MVC and Razor migration of the internal Avior Marine crewing application. It uses the existing AMS SQL Server database for legacy identity and crew data, and is being rebuilt incrementally.

This repository is private. Do not share source code, screenshots, credentials, or company data outside the organization.

Read [CONTRIBUTING.md](CONTRIBUTING.md) before making a change.

## Quick start

The application requires access to an approved development or test copy of the AMS SQL Server database. It does not create the legacy database schema.

1. Install the prerequisites below.
2. Clone this repository and open `AviorCrewMgt.slnx`.
3. Store the approved SQL connection string in .NET user secrets.
4. Build and run the web project.
5. Run the automated tests.

~~~powershell
git clone https://github.com/Avior-Marine-Inc-IT-Department/AMS-Dotnet-10.git
Set-Location AMS-Dotnet-10
$connectionString = Read-Host "Enter the approved development SQL Server connection string"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" $connectionString --project AviorCrewMgt.Web
dotnet build AviorCrewMgt.slnx
dotnet test AviorCrewMgt.slnx
dotnet run --project AviorCrewMgt.Web --launch-profile https
~~~

The `https` profile uses `https://localhost:7022` and `http://localhost:5235`. Visual Studio can run the same project with the `https` launch profile.

## Prerequisites

- Visual Studio with the ASP.NET and web development workload, or another editor.
- .NET 10 SDK.
- Git for Windows.
- Access to the approved development or test SQL Server database.
- Membership in the Avior Marine GitHub organization with two-factor authentication enabled.
- Optional: GitHub CLI for creating and reviewing pull requests from the terminal.

Check the .NET SDK with `dotnet --list-sdks`. A `10.x` SDK must be listed.

## Configuration and secrets

The web project reads its database connection from the configuration key `ConnectionStrings:DefaultConnection`. Its user secrets identifier is `AviorCrewMgt-Web-Local`.

Set the connection string from PowerShell without putting it in a command history:

~~~powershell
$connectionString = Read-Host "Enter the approved development SQL Server connection string"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" $connectionString --project AviorCrewMgt.Web
~~~

Inspect or remove the local value with:

~~~powershell
dotnet user-secrets list --project AviorCrewMgt.Web
dotnet user-secrets remove "ConnectionStrings:DefaultConnection" --project AviorCrewMgt.Web
~~~

.NET user secrets are stored in your Windows profile, outside the repository. They are not encrypted and are only a development convenience. Never commit connection strings, passwords, tokens, certificates, production records, or user-secrets files. Production configuration must be provided by the deployment environment.

The repository does not contain an approved database connection string. Request development database access through the project’s established internal process. Do not paste connection details into issues, pull requests, source files, or chat.

## Database approach

The application currently accesses SQL Server through `Microsoft.Data.SqlClient`; it does not use Entity Framework Core, a `DbContext`, or EF migrations. The legacy AMS schema is maintained outside this project, and this application must not alter it without explicit approval.

Application-owned schema changes are tracked as SQL scripts. For example, `AviorCrewMgt.Infrastructure/Administration/CreateGroupPrincipalScope.sql` documents the access-scope schema added for the new application. Review a script and test it against an isolated database copy before applying it. Do not run schema changes against the shared test or production database without approval.

When a change needs database objects:

1. Add or update the SQL script in the appropriate Infrastructure folder.
2. Include the script and its purpose in the pull request.
3. Confirm that the script preserves the legacy AMS schema and existing data.
4. Test against an isolated database copy, or obtain approval before using a shared test database.
5. Arrange production deployment through the application’s approved release process.

Do not use `dotnet ef` or Package Manager Console migration commands in this repository.

## Run, build, and test

Run these commands from the repository root:

~~~powershell
dotnet restore AviorCrewMgt.slnx
dotnet build AviorCrewMgt.slnx
dotnet test AviorCrewMgt.slnx
dotnet run --project AviorCrewMgt.Web --launch-profile https
dotnet watch --project AviorCrewMgt.Web --launch-profile https
~~~

To run one test by name:

~~~powershell
dotnet test AviorCrewMgt.slnx --filter "FullyQualifiedName~ActiveCrewAccessTests"
~~~

Tests are in `tests/AviorCrewMgt.Tests` and use xUnit. Current automated tests cover authorization and crew access policies. They do not require a live database unless a test explicitly says otherwise.

Before opening a pull request, build and run the tests locally. GitHub Actions currently checks pull request titles, issue references, approval status, and secrets; it does not restore, build, or test the .NET solution.

## Solution structure

~~~text
.github/
  ISSUE_TEMPLATE/                Bug and feature issue forms
  workflows/                     Pull request, review, main-branch, and secret checks
  dependabot.yml                 Weekly GitHub Actions and NuGet update checks
AviorCrewMgt.Application/         Application and authorization policies
AviorCrewMgt.Infrastructure/      SQL Server access, readers, stores, and SQL scripts
AviorCrewMgt.Web/                 ASP.NET Core MVC, Razor views, and static files
tests/AviorCrewMgt.Tests/         xUnit tests
docs/                             Architecture notes and project documentation
AviorCrewMgt.slnx                 Visual Studio solution
CONTRIBUTING.md                   Branch, commit, pull request, and review process
README.md                         Project setup and reference guide
~~~

Keep business and authorization rules in the Application layer where practical. Infrastructure owns database access. The Web project handles MVC, Razor, authentication integration, and HTTP-specific behavior. Tests are kept under `tests`.

## GitHub repository checks

The workflows in `.github/workflows` behave as follows:

| Workflow | What it does |
| --- | --- |
| `pr-checks.yml` | Checks the pull request title format and requires an issue reference in the pull request description. |
| `review-gate.yml` | Reports failure unless there is an approval from someone other than the author on the current pull request commit. Repository settings must require this check for it to block merging. |
| `main-guard.yml` | After a commit reaches `main`, reports a direct push without a merged pull request and opens a policy issue. It does not prevent the push. |
| `secret-scan.yml` | Runs Gitleaks on pull requests and pushes to `main`. It detects secrets after they enter the GitHub workflow; rotate any exposed credential. |

The pull request template, issue forms, and Dependabot configuration are also under `.github`. A green workflow result does not mean the .NET solution built or the tests passed.

## Troubleshooting

| Problem | Check |
| --- | --- |
| Startup reports a missing `DefaultConnection` | Set `ConnectionStrings:DefaultConnection` with `dotnet user-secrets` for `AviorCrewMgt.Web`. |
| SQL login fails or the database cannot be opened | Verify access to the approved development/test server and that the connection string names the correct database. Do not share the connection string when requesting help. |
| The browser reports an untrusted local certificate | Run `dotnet dev-certs https --trust`, then restart the browser. |
| The local address is already in use | Stop the other application instance or select an available local port in `AviorCrewMgt.Web/Properties/launchSettings.json`. |
| `git push` reports a non-fast-forward rejection | Fetch and merge the remote branch. Do not force push. |
| Push access is denied | Check the GitHub account signed into Visual Studio or Git Credential Manager and confirm organization access. |
| Many unrelated lines appear changed | Check line endings and `.gitattributes`. Do not commit a formatting-only change unless it is intended. |

## Git terms

| Term | Meaning |
| --- | --- |
| Branch | A separate line of work used to keep changes isolated until review. |
| Commit | A saved snapshot of repository changes. |
| Push | Uploading local commits to GitHub. |
| Pull request | A proposed change from a branch into `main`, with checks and review. |
| Issue | A tracked bug, task, or feature request. |
| Squash merge | Combining a pull request’s changes into one commit on `main`. |
| Workflow | A GitHub Actions file that defines automated checks or actions. |
