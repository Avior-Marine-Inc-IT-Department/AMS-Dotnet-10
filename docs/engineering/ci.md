# Build checks and failure issues

Build and test restores AviorCrewMgt.slnx, compiles the full Release solution including Razor views, and runs xUnit using those binaries. It runs on changes to PRs targeting main and on pushes to main, including direct pushes. Updating a PR cancels its obsolete build. The runner uses .NET 10 on Linux without an AMS connection string.

| Result | Team response |
| --- | --- |
| PR build fails | Open the failed step on the PR, correct the branch, and push again. |
| Current main build fails | The reporter opens or updates one issue containing the commit and run link. A successful build of the current main commit closes it. |
| Secret scan fails | The reporter opens or updates a separate issue for the affected event and branch. Inspect the linked run, rotate any exposed credential, and close the issue after investigation. |
| Run is canceled | No issue is created. |

The reporter runs from the default branch and uses run metadata only. It needs GitHub Issues enabled and permission to write issues. Its first live end-to-end check is possible after the workflow reaches main. Push checks report after a commit lands. Deployment and direct-push policy alerts are outside this workflow.

[Build workflow](../../.github/workflows/build-test.yml) · [Failure reporter](../../.github/workflows/report-failures.yml) · [Secret scan](../../.github/workflows/secret-scan.yml)
