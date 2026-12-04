# Signing in

The MVC login form posts to Account/Login. LegacySignInService looks up the account by username through LegacyAccountReader and verifies its stored ASP.NET Identity password hash. Both a successful verification and a successful verification that recommends rehashing permit login. Verification leaves the legacy hash in place.

The Web project issues the AviorCrewMgt.Auth cookie with the account ID and username. Crew requests use the ID to resolve current access. An anonymous visitor to a protected page is sent to login. An authenticated user without the required access receives HTTP 403.

[Account controller](../../AviorCrewMgt.Web/Controllers/AccountController.cs) · [Sign-in service](../../AviorCrewMgt.Web/Identity/LegacySignInService.cs)
