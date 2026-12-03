# Contributing

This guide describes the contribution process for AviorCrewMgt. Read [README.md](README.md) for setup, database access, and build commands.

## Rules

1. Do not commit directly to `main`. Make changes on a branch and submit a pull request.
2. Start work from a GitHub issue. Create or select the issue before creating the branch.
3. Keep each branch and pull request focused on one issue.
4. Request review from another project contributor. Do not approve or merge your own pull request.
5. Do not merge while required checks are failing or still running.
6. Never commit passwords, connection strings, keys, tokens, certificates, production records, or user-secrets files.
7. Do not force push or rewrite shared branch history.
8. Build and run tests locally before opening a pull request. Current GitHub Actions do not build or test the .NET solution.

## Change process

### 1. Create or select an issue

Open the repository’s Issues page and select an existing task or file an issue using the bug or feature form. Note its number; use it in the branch name and pull request.

### 2. Update `main` and create a branch

Run these commands from the repository root:

~~~powershell
git switch main
git pull
git switch -c docs/123-update-project-guides
~~~

Replace `123` and the branch description with the issue number and a short, lowercase description. Use `feat`, `fix`, `docs`, `refactor`, `test`, `chore`, or `ci` as the branch prefix to match the work type.

In Visual Studio, switch to `main`, pull, then use **Git > New Branch**. Base the branch on `main` and check out the new branch.

Confirm the current branch before editing with:

~~~powershell
git branch --show-current
~~~

### 3. Make and review the changes

- Keep the change focused on its issue.
- Follow `.editorconfig` and the existing project boundaries.
- Put SQL access in `AviorCrewMgt.Infrastructure`, application and authorization policies in `AviorCrewMgt.Application`, and HTTP or Razor behavior in `AviorCrewMgt.Web`.
- Add or update automated tests when behavior changes.
- Do not commit generated files such as `bin`, `obj`, `.vs`, or personal IDE settings.
- Read the full diff and check for secrets before committing.

### 4. Build and test

Run from the repository root:

~~~powershell
dotnet build AviorCrewMgt.slnx
dotnet test AviorCrewMgt.slnx
~~~

Also run the application and manually verify user-visible behavior when the change affects the interface or request flow. Do not claim that GitHub CI passed a build: no .NET build-and-test workflow is currently configured.

### 5. Commit

Use a conventional commit title:

~~~text
type(scope): imperative summary
~~~

Allowed types are `feat`, `fix`, `chore`, `docs`, `refactor`, `test`, and `ci`. Use a lowercase scope such as `access`, `crew`, `auth`, `db`, or `readme`. Keep the summary concise, in imperative mood, and without a trailing period.

Examples:

~~~text
docs(readme): document local setup
fix(crew): handle missing vessel assignment
test(access): cover principal scope
~~~

When the reason is not clear, add a short body explaining why the change is needed. Link the issue in the pull request description.

Before committing:

~~~powershell
git status
git diff
git diff --check
~~~

Stage only the intended files, then commit:

~~~powershell
git add README.md CONTRIBUTING.md
git commit -m "docs(readme): update project guides"
~~~

For Visual Studio, inspect **Git Changes**, stage only the files for the issue, enter the commit title, and select **Commit Staged**.

### 6. Push the branch

~~~powershell
git push -u origin HEAD
~~~

In Visual Studio, use **Git Changes > Push**. Do not push directly to `main`.

### 7. Open a pull request

Open a pull request from the pushed branch to `main`. Use the repository pull request template.

- Use a title such as `docs(readme): update project guides`.
- Describe what changed and why.
- Include `Closes #123` or `Refs #123` with the issue number in the pull request body.
- Describe how the change was verified.
- Request review from another contributor.
- Tick checklist items only when they are true.

The title and issue reference are checked by `pr-checks.yml`. `review-gate.yml` checks for approval on the current revision. A new commit after approval requires a new approval. These checks do not build or test the application.

### 8. Respond to review and merge

Address review feedback on the same branch, commit the updates, and push again. Re-request review after pushing. A designated reviewer merges an approved pull request after all checks pass, using the repository’s configured merge method.

After the pull request is merged:

~~~powershell
git switch main
git pull
git branch -d docs/123-update-project-guides
~~~

Use your actual branch name in place of the example.

## Database changes

This application uses direct SQL access through `Microsoft.Data.SqlClient`; it does not use Entity Framework Core migrations. Do not add `dotnet ef` commands or claim a model migration is required.

- Preserve the legacy AMS database schema unless the change has explicit approval.
- Track application-owned schema changes as SQL scripts under `AviorCrewMgt.Infrastructure`.
- Include schema scripts and explain their application order in the pull request.
- Test scripts against an isolated database copy when available.
- Never apply unreviewed changes to a shared test or production database.
- Coordinate shared or production database changes through the approved internal release process.

## Security and configuration

- Store development connection strings in .NET user secrets as described in the README.
- Never place credentials in `appsettings*.json`, source code, logs, screenshots, issue reports, or pull request text.
- Do not commit local database files or personal configuration.
- If a credential reaches Git history, treat it as exposed: notify the project owner and rotate it. Removing it in a later commit does not remove it from history.

## GitHub checks

| Check | What it checks |
| --- | --- |
| Pull request title | Title follows `type(scope): description`. |
| Issue reference | Pull request description refers to an issue number. |
| Review gate | A non-author approved the current pull request commit. |
| Secret scan | Gitleaks scans pull request and `main` history for secrets. |
| Main guard | Reports a push to `main` that did not come from a merged pull request, after the push has landed. |

The `main-guard` is an alert, not a prevention mechanism. Repository rules and team practice must prevent direct pushes. Green GitHub checks do not replace local build, test, or manual verification.

## Recovering from common mistakes

### Changes are on the wrong branch and are not committed

~~~powershell
git stash -u
git switch docs/123-update-project-guides
git stash pop
~~~

Use the actual target branch name. Resolve any conflicts and review the result before committing.

### A commit was created on `main` but has not been pushed

Do not push it. Preserve the commit by creating a branch at the current commit:

~~~powershell
git switch -c docs/123-update-project-guides
~~~

Then stop and ask the project owner to restore the local `main` branch safely. Do not reset or discard files until all uncommitted changes and commits are accounted for.

### A commit was pushed to `main` by mistake

Do not force push or rewrite history. Notify the project owner and follow up with a corrective pull request. The main guard workflow may open a policy issue.

### A push is rejected as non-fast-forward

Fetch the remote branch, review the incoming changes, merge them, resolve conflicts, then push. Do not force push.

### A secret was committed

Treat it as exposed. Notify the project owner and rotate the credential at its source. Deleting the value in a later commit does not remove it from history.

## Quick reference

~~~powershell
git switch main
git pull
git switch docs/123-update-project-guides
git status
git diff
dotnet build AviorCrewMgt.slnx
dotnet test AviorCrewMgt.slnx
git add README.md CONTRIBUTING.md
git commit -m "docs(readme): update project guides"
git push -u origin HEAD
~~~

Use the issue number and branch name associated with the work. Do not commit directly to `main`.
