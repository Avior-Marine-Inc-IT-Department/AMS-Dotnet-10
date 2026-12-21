# AviorCrewMgt

AviorCrewMgt is the .NET 10 MVC and Razor migration of Avior Marine’s internal crewing application. It uses the existing AMS SQL Server database for legacy identity and crew data.

This is a private internal application. Do not share source code, credentials, screenshots, or company data outside the organization.

Read [CONTRIBUTING.md](CONTRIBUTING.md) before changing the project.

Read the approved [software architecture and developer implementation guide (Version 1.0)](docs/architecture.md) before implementing or extending features. See the [documentation index](docs/README.md) for the system and business module guides, database documentation and engineering workflows.

## Contents

1. [Quick start](#1-quick-start)
2. [Prerequisites](#2-prerequisites)
3. [Get the code](#3-get-the-code)
4. [Configuration and secrets](#4-configuration-and-secrets)
5. [Database and migrations](#5-database-and-migrations)
6. [Run the application](#6-run-the-application)
7. [Build, test, and format](#7-build-test-and-format)
8. [Git and GitHub in Visual Studio 2026](#8-git-and-github-in-visual-studio-2026)
9. [Repository layout](#9-repository-layout)
10. [GitHub configuration](#10-github-configuration)
11. [Troubleshooting](#11-troubleshooting)
12. [Getting help](#12-getting-help)

## 1. Quick start

You need the .NET 10 SDK, Git, organization repository access, and an approved development or test SQL Server connection.

~~~powershell
git clone https://github.com/Avior-Marine-Inc-IT-Department/AMS-Dotnet-10.git
Set-Location AMS-Dotnet-10
$connectionString = Read-Host "Enter the approved development SQL Server connection string"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" $connectionString --project AviorCrewMgt.Web
dotnet build AviorCrewMgt.slnx
dotnet test AviorCrewMgt.slnx
dotnet run --project AviorCrewMgt.Web --launch-profile https
~~~

The HTTPS launch profile uses https://localhost:7022 and http://localhost:5235.

## 2. Prerequisites

| Tool | Why it is needed | How to check |
| --- | --- | --- |
| Visual Studio 2026 with ASP.NET and web development workload | IDE, debugger, and test runner | Check the Visual Studio Installer workloads |
| .NET 10 SDK | Builds and runs the application | dotnet --list-sdks lists a 10.x SDK |
| Git for Windows | Source control and Git Credential Manager | git --version |
| Approved development/test SQL Server access | Application data | Confirm access with the database owner |
| GitHub organization access with two-factor authentication | Clone and push access | Open the repository on GitHub |
| GitHub CLI (optional) | Create and inspect pull requests from a terminal | gh --version |

Set your Git author details once. The email should match an address on your GitHub account.

~~~powershell
git config --global user.name "Your Name"
git config --global user.email "you@example.com"
~~~

Sign in to GitHub in Visual Studio through **File > Account Settings**. Git Credential Manager opens a browser sign-in when the command line needs credentials.

## 3. Get the code

**Command line**

~~~powershell
git clone https://github.com/Avior-Marine-Inc-IT-Department/AMS-Dotnet-10.git
Set-Location AMS-Dotnet-10
~~~

**Visual Studio 2026**

1. Select **Git > Clone Repository**.
2. Paste the repository URL or choose it from the GitHub list.
3. Choose a local folder and select **Clone**.
4. Open **AviorCrewMgt.slnx** through **File > Open > Project/Solution**.

## 4. Configuration and secrets

The web project reads its SQL Server connection from **ConnectionStrings:DefaultConnection**. Its user secrets identifier is **AviorCrewMgt-Web-Local**. Set your approved development/test connection string in user secrets:

~~~powershell
$connectionString = Read-Host "Enter the approved development SQL Server connection string"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" $connectionString --project AviorCrewMgt.Web
dotnet user-secrets list --project AviorCrewMgt.Web
~~~

In Visual Studio, right-click **AviorCrewMgt.Web** in Solution Explorer and select **Manage User Secrets**.

User secrets are stored in your Windows profile and are not encrypted. They keep values out of Git; they are not a secure vault. Never commit connection strings, passwords, tokens, certificates, production records, or secrets files. Production settings come from the deployment environment.

## 5. Database and migrations

The application currently uses Microsoft.Data.SqlClient directly. It does not have an Entity Framework Core DbContext or EF migration project. The legacy AMS schema is maintained outside this repository and must not be changed without approval.

Application-owned schema changes are tracked as SQL scripts under **AviorCrewMgt.Infrastructure**. The approved convention places future versioned migration scripts in **AviorCrewMgt.Infrastructure/Database/Migrations/**. The existing unversioned access-scope script is **AviorCrewMgt.Infrastructure/Administration/CreateGroupPrincipalScope.sql** and must be reconciled with the execution history before being assigned a migration version. See the [database documentation and migration register](docs/database/README.md).

### Migration rules

1. Preserve the legacy AMS schema and its existing data.
2. Include a versioned SQL script for new application-owned schema changes and the relevant migration documentation in the pull request. Preserve released migration versions.
3. Test scripts against an isolated database copy. Get approval before applying changes to a shared test or production database.
4. Never use EF migration commands against this solution; no EF migration project is configured.

Database commands and support can differ when an EF-backed project is added later. Until then, use the checked-in SQL scripts and the project’s approved database release process.

## 6. Run the application

Run commands from the repository root.

| Task | Command line | Visual Studio 2026 |
| --- | --- | --- |
| Restore packages | dotnet restore AviorCrewMgt.slnx | Restore automatically on open or select **Build > Restore NuGet Packages** |
| Run | dotnet run --project AviorCrewMgt.Web --launch-profile https | Set AviorCrewMgt.Web as startup project, select https, press **Ctrl+F5** |
| Debug | dotnet run, then attach debugger | Press **F5** |
| Stop | **Ctrl+C** | **Shift+F5** |

The launch URLs are configured in **AviorCrewMgt.Web/Properties/launchSettings.json**. To reload the app after file changes, use:

~~~powershell
dotnet watch --project AviorCrewMgt.Web --launch-profile https
~~~

## 7. Build, test, and format

Run these commands from the repository root before opening a pull request.

| Task | Command line | Visual Studio 2026 |
| --- | --- | --- |
| Build the solution | dotnet build AviorCrewMgt.slnx | **Build > Build Solution** or **Ctrl+Shift+B** |
| Run all tests | dotnet test AviorCrewMgt.slnx | **Test > Test Explorer > Run All Tests** |
| Run matching tests | dotnet test AviorCrewMgt.slnx --filter "FullyQualifiedName~ActiveCrewAccessTests" | Search in Test Explorer and run the matching tests |
| Check formatting | dotnet format AviorCrewMgt.slnx --verify-no-changes | Review formatting in the changed files |
| Apply formatting | dotnet format AviorCrewMgt.slnx | **Edit > Advanced > Format Document** |

Tests are in **tests/AviorCrewMgt.Tests** and use xUnit. The Build and test workflow runs the Release build and xUnit suite on PRs to main and pushes to main.

## 8. Git and GitHub in Visual Studio 2026

Use either the command line or Visual Studio. Do not make changes directly on **main**.

| Task | Command line | Visual Studio 2026 |
| --- | --- | --- |
| Update main | git switch main, then git pull | Choose **main** in the status bar, then **Git > Pull** |
| Create a branch | git switch -c feature/crew-scope | Select branch in status bar, then **New Branch** |
| Review changes | git status, then git diff | Open **View > Git Changes** |
| Commit staged files | git add README.md, then git commit -m "docs(readme): update guide" | Stage intended files, enter a message, select **Commit Staged** |
| Push a branch | git push -u origin HEAD | Select **Push** in Git Changes |
| Open a pull request | gh pr create | Use the pull request command in Git Changes or Git menu |

The full team process is in [CONTRIBUTING.md](CONTRIBUTING.md).

## 9. Repository layout

~~~text
.github/
  PULL_REQUEST_TEMPLATE.md
  dependabot.yml
  workflows/build-test.yml
  workflows/report-failures.yml
  workflows/secret-scan.yml
  workflows/documentation-reminder.yml
AviorCrewMgt.Application/         Application and authorization policies
AviorCrewMgt.Infrastructure/      SQL Server access, stores, and SQL scripts
AviorCrewMgt.Web/                 MVC application, Razor views, and static assets
tests/AviorCrewMgt.Tests/         xUnit tests
scripts/create-labels.sh          Creates standard GitHub repository labels
docs/                            Architecture, system and business module guides, database and engineering documentation
AviorCrewMgt.slnx                 Visual Studio solution
README.md                         Project setup and reference guide
CONTRIBUTING.md                   Team contribution process
~~~

## 10. GitHub configuration

This private repository uses GitHub Free, where branch protection and rulesets are not available to this organization. The team follows the working agreement in [CONTRIBUTING.md](CONTRIBUTING.md); GitHub reports build, test, and secret-scan results.

The team uses squash merges. A push to main triggers checks after the commit lands, including when someone pushes directly.

### Files

| File | Purpose |
| --- | --- |
| .github/PULL_REQUEST_TEMPLATE.md | Pre-fills a pull request description with what, why, how to test, and a short checklist. It does not enforce the checklist. |
| .github/dependabot.yml | Checks GitHub Actions and NuGet dependencies weekly and proposes updates through pull requests. |
| .github/workflows/build-test.yml | Builds the solution and runs xUnit on PRs to main and pushes to main. |
| .github/workflows/report-failures.yml | Tracks failures as described in the [CI guide](docs/engineering/ci.md). |
| .github/workflows/secret-scan.yml | Runs Gitleaks on pull requests and pushes to main. A finding fails the workflow. It reports secrets after the fact and does not stop a push. |
| .github/workflows/documentation-reminder.yml | Reminds authors of PRs with likely application changes to update relevant documentation or explain why no update is needed. Advisory, rather than a merge-blocking check. |
| scripts/create-labels.sh | Creates the standard labels in a repository. After gh auth login, run bash scripts/create-labels.sh ORG/REPO with the repository’s actual owner/name. |

How to read this as a contributor:

- A red Secret scan means a secret may be in the code. Follow [I committed a secret](CONTRIBUTING.md#i-committed-a-secret).
- Check the Build and test result before merging. See the [developer documentation](docs/README.md) for module behavior and CI troubleshooting.
- Review and merge Dependabot pull requests like any other pull request.

## 11. Troubleshooting

| Problem | Check |
| --- | --- |
| Missing connection string or null configuration | Set ConnectionStrings:DefaultConnection in user secrets for AviorCrewMgt.Web. |
| Cannot open database or SQL login fails | Confirm approved server access and verify the database name and credentials locally. Do not share the connection string. |
| dotnet ef is not recognized | This solution does not use EF migrations. Use the SQL scripts listed in [Migration rules](#migration-rules). |
| Unable to create a 'DbContext' when running dotnet ef | This solution has no DbContext or EF migration project. Do not run dotnet ef commands against it. |
| Untrusted local HTTPS certificate | Run dotnet dev-certs https --trust, then restart the browser. |
| git push rejected as non-fast-forward | Fetch and merge the remote branch, resolve conflicts, then push. Do not force push. |
| Permission denied or 403 on push | Check the GitHub account signed into Visual Studio or Git Credential Manager and confirm organization access. |

## 12. Getting help

- Bugs and tasks: use ClickUp (a GitHub issue is also fine).
- Questions about setup or a failed check: contact the project lead.
- Never post secrets, connection strings, or company data in an issue, pull request, ClickUp, or chat. If a secret was exposed, tell the lead and rotate it.
