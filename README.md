# AviorCrewMgt

## Local connection setup

Set the development connection string with .NET User Secrets. Do not commit database credentials in appsettings.json.

PowerShell command:

    dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your local or test connection string>" --project AviorCrewMgt.Web
