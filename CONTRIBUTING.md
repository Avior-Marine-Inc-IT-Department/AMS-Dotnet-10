# Contributing

## Development expectations

- Target .NET 10 and follow the existing Web, Application, Infrastructure, and test project boundaries.
- Keep crew scope and action authorization in application/server code. Hiding a link or button is not authorization.
- Preserve the legacy database schema unless an approved migration explicitly changes it.
- Do not put connection strings, passwords, tokens, or production data in the repository.
- Use a local database copy for tests that mutate AMS identity or access records.

## Before opening a pull request

1. Restore and build AviorCrewMgt.slnx.
2. Run dotnet test AviorCrewMgt.slnx.
3. Describe the behavior changed and link an issue in the pull request body.
4. Include reversible database migration scripts when a schema change is needed.
5. Request review from another project contributor.

The repository currently has no .NET build-and-test GitHub Actions workflow. A green policy workflow does not establish that the application builds or its tests pass.