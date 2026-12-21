# Contributing
This guide explains how to work on AviorCrewMgt as a team. Follow the approved [software architecture and developer implementation guide](docs/architecture.md). For local setup and database access, read [README.md](README.md).
## Rules
GitHub Free cannot enforce these rules for this private organization. The team relies on everyone following this agreement.

1. Never push directly to main. Branch from main and open a pull request.
2. The project lead reviews and approves every pull request and is the only person who merges, using Squash and merge.
3. Do not merge while a check is red or running, or without approval.
4. Build the solution and run all tests locally before opening a pull request. GitHub repeats these checks on PRs targeting main and pushes to main. See the [CI guide](docs/engineering/ci.md).
5. Never commit secrets. Store development credentials in .NET user secrets.
## Making a change
### 1. Start from the latest main
| Terminal | Visual Studio 2026 |
| --- | --- |
| git switch main, then git pull | Select main in the status bar, then Git > Pull |
### 2. Create a branch
Branch from the updated main. An issue number in the branch name is optional.

| Terminal | Visual Studio 2026 |
| --- | --- |
| git switch -c feature/crew-scope | Select New Branch, base it on main, name it, and check out the branch |

Check the current branch before editing: run git branch --show-current, or read the branch name in Visual Studio’s status bar.
### 3. Make focused changes and commit often
Keep changes small and focused. Follow the existing style, add or update tests when behavior changes, and do not commit generated files such as bin, obj, .vs, or personal IDE settings.

| Terminal | Visual Studio 2026 |
| --- | --- |
| Review git status and git diff | Review Git Changes |
| git add FILE, then git commit -m "type(scope): summary" | Stage intended files, enter the message, select Commit Staged |

Read the changed-file list before committing. Do not stage unrelated changes or credentials.
### 4. Keep the branch updated with main
| Terminal | Visual Studio 2026 |
| --- | --- |
| git fetch origin, then git merge origin/main | Git > Fetch, then merge origin/main into your branch in Git Repository |

Resolve conflicts before continuing. See [Merge conflicts](#merge-conflicts).
### 5. Complete the pre-PR checklist
- [ ] dotnet build AviorCrewMgt.slnx -c Release succeeds.
- [ ] dotnet test AviorCrewMgt.slnx -c Release passes.
- [ ] dotnet format AviorCrewMgt.slnx --verify-no-changes reports no changes.
- [ ] Include the reviewed versioned SQL migration and database documentation when the schema changes. Use the approved [migration convention](docs/database/migrations/README.md). If an EF-backed data project is introduced in the future, follow its approved migration procedure.
- [ ] Read the full diff and confirm there are no secrets.
- [ ] Run the application and manually check user-visible changes.
- [ ] Update the relevant architecture, module and database documentation when affected, or document why no update is needed in the pull request.
For a failed PR build, open the failed step, reproduce it locally in Release, and push the fix to the same branch. A failed build on the current main commit opens or updates a tracking issue. For secret-scan failures, follow [I committed a secret](#i-committed-a-secret) if exposure is confirmed.

When changing module behavior, update its guide in the [documentation index](docs/README.md) alongside the code. Complete the Documentation section of the pull request description, giving a reason if no documentation update is needed. The [documentation reminder workflow](docs/engineering/ci.md#documentation-reminder) flags likely application changes for review.

### 6. Push the branch
| Terminal | Visual Studio 2026 |
| --- | --- |
| git push -u origin HEAD | Select Push in Git Changes |
### 7. Open a pull request
Open a pull request from your branch to main. Use the repository template and request the lead as reviewer. Describe what changed, why, and how you tested it. Link the ClickUp task or a GitHub issue if one exists; Closes #number is optional.
### 8. Respond to review comments
Respond to every comment. Make changes on the same branch, commit, push, and request review again. By agreement, the lead reviews the updated version after each new commit.
### 9. The lead squash merges
Before merging, open the PR checks and confirm **Build and test** and **Secret scan** passed for the latest revision. After approval, the lead selects **Squash and merge**.
### 10. Clean up the local branch
After the pull request is merged, update main and delete your branch.

| Terminal | Visual Studio 2026 |
| --- | --- |
| git switch main, git pull, then git branch -d feature/crew-scope | Switch to main, pull, then delete the branch in Git Repository |
## Commit messages and pull request titles
Use this team convention:

~~~text
type(scope): summary
~~~

| Type | Use for |
| --- | --- |
| feat | New feature or behavior |
| fix | Bug fix |
| refactor | Behavior-preserving code change |
| test | Adding or changing tests |
| docs | Documentation only |
| chore | Maintenance, dependencies, or tooling |
| ci | Workflow and build automation changes |

Use lowercase type and scope. Write the summary in the imperative mood, keep it concise, and omit the final period.

Good examples:

~~~text
docs(readme): explain local setup
feat(access): grant principal-scoped crew access
~~~

Bad examples:

~~~text
fixed stuff
WIP
update
~~~

The pull request title becomes the commit message on main. The lead corrects it at merge time if needed. This is a team convention, not an automated check.
## Branch names
Use type/short-name. The issue number is optional.

| Prefix | Use for | Example |
| --- | --- | --- |
| feature/ | New functionality | feature/crew-scope or feature/42-crew-scope |
| fix/ | Bug fixes | fix/null-assignment |
| chore/ | Maintenance or configuration | chore/update-packages |
| docs/ | Documentation | docs/readme-setup |
| test/ | Tests | test/crew-access |

Delete a branch after merge. Do not reuse a branch for unrelated work.
## Pull requests
Keep each pull request focused on one purpose and aim for about 400 changed lines or fewer. Split larger work when possible. Do not combine unrelated behavior, formatting, or refactoring.

Example matching the repository template:

~~~markdown
## What
Document local setup and contribution steps.
## Why
Clarify the process for the development team.
## How to test
1. Check internal Markdown links.
2. Run git diff --check.
## Checklist
- [x] Builds and tests pass locally
- [x] No secrets or credentials committed
- [x] Reviewed migration and database documentation included, if the schema changed
~~~

Tick only true statements. Use a draft pull request when requesting early feedback before the work is ready for review.
## Code review
Authors review their own diff first and respond to every comment.

Reviewers check:

- [ ] The change matches the task.
- [ ] The implementation follows the approved architecture, or a justified deviation is approved by the project lead.
- [ ] Edge cases and null values are handled.
- [ ] Tests cover changed behavior.
- [ ] Authorization, validation, SQL, and secret handling are safe.
- [ ] Database changes are safe and reversible.
- [ ] The pull request title is clear.
- [ ] Relevant documentation is updated or the reason for no update is documented.
- [ ] All checks are green.
## Database migrations in a PR
The legacy AMS schema is maintained outside this project. Do not change it without approval. The application uses Microsoft.Data.SqlClient and tracks application-owned schema changes as SQL scripts.

- Include the versioned SQL script with code that depends on its schema change, following the [migration convention](docs/database/migrations/README.md).
- State the script’s purpose and application order in the pull request.
- Validate migrations against an isolated database copy before shared-environment execution.
- Do not apply unreviewed changes to shared test or production databases.
- If an EF-backed data project is introduced, include its migration and check for pending model changes.

See [Database and migrations](README.md#5-database-and-migrations) and [Migration rules](README.md#migration-rules).
## Secrets
- Store development connection strings in .NET user secrets; see [README.md](README.md#4-configuration-and-secrets).
- Never commit passwords, connection strings, keys, tokens, certificates, production records, or secrets files.
- Keep secrets out of code, logs, screenshots, ClickUp, GitHub issues, pull requests, and chat.
- A secret in Git history remains exposed even after it is deleted.
### I committed a secret
1. Stop. Do not push if the commit is still local.
2. Tell the lead immediately.
3. Rotate the credential at its source first; treat it as compromised.
4. The lead decides whether history cleanup is needed.
5. Update your local user secret with the rotated value.
## When something goes wrong
### A commit was created on main locally and was not pushed
Do not push it. Preserve it on a branch and tell the lead so local main can be restored safely.

~~~powershell
git switch -c feature/crew-scope
~~~
### Files were edited on the wrong branch and are uncommitted
~~~powershell
git stash -u
git switch feature/crew-scope
git stash pop
~~~

Review the restored files and resolve conflicts before committing.
### Merge conflicts
**Terminal**

1. Run git fetch origin, then merge origin/main into your branch.
2. Resolve the conflict markers in each file.
3. Stage the resolved files, commit, build, test, and push.

**Visual Studio 2026**

1. Fetch and merge origin/main into your branch in Git Repository.
2. Open each conflict in Merge Editor and choose the correct result.
3. Select Accept Merge, then commit, build, test, and push.
### Push rejected as non-fast-forward
Fetch and merge remote changes, resolve conflicts, then push. Never force push.

If you pushed to main by mistake, tell the lead immediately and do not force push.
## Quick reference
~~~powershell
git switch main
git pull
git switch -c feature/crew-scope
git status
git diff
dotnet build AviorCrewMgt.slnx -c Release
dotnet test AviorCrewMgt.slnx -c Release
git add FILE
git commit -m "type(scope): summary"
git push -u origin HEAD
~~~

| Do | Do not |
| --- | --- |
| Branch from the latest main | Commit or push directly to main |
| Keep changes focused | Mix unrelated work |
| Link a task when one exists | Require a GitHub issue |
| Wait for approval and green checks | Merge red or unapproved changes |
| Use user secrets for credentials | Commit secrets or force push |
