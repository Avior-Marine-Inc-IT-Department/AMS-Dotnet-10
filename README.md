# AviorCrewMgt

AviorCrewMgt is the .NET 10 MVC/Razor migration of the legacy AMS crewing application. It uses the existing AMS SQL Server database for legacy identity and crew records. The migration is being delivered incrementally, with crew access and administration as the current foundation.

## Solution layout

- AviorCrewMgt.Web contains the MVC application, controllers, views, and static assets.
- AviorCrewMgt.Application contains authorization rules and application models.
- AviorCrewMgt.Infrastructure contains SQL Server access and persistence.
- tests/AviorCrewMgt.Tests contains xUnit tests.

## Local connection setup

Set the development connection string with .NET User Secrets. Do not commit database credentials in appsettings.json.

    dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your local or test connection string>" --project AviorCrewMgt.Web

Run the web application from Visual Studio or with:

    dotnet run --project AviorCrewMgt.Web

Run the tests with:

    dotnet test AviorCrewMgt.slnx

## Repository checks

The current GitHub workflows check pull request titles, issue references, review status, direct pushes to main, and leaked secrets. The repository does not yet have a .NET restore/build/test CI workflow. Add that workflow before treating pull requests as fully verified.

The review workflow reports whether a non-author approval exists on the current revision. Configure GitHub rulesets or branch protection to require its status check if approval must block merging. The main guard reports direct pushes after they reach main; it does not prevent them.