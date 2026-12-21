# Identity

[Documentation index](../README.md)

**Classification:** System module

**Status:** Legacy sign-in and sign-out implemented. Additional account lifecycle requirements are pending.

## Purpose and responsibilities

Authenticate AMS users and maintain the browser session. Supply the account identity used by authorization and business services.

## Functional requirements and workflow

| Capability | Status |
| --- | --- |
| Sign in using an existing OLD AMS account | Implemented |
| Verify legacy ASP.NET Identity password hashes | Implemented |
| Issue and remove the authentication cookie | Implemented |
| Enhanced login throttling and session controls | Approved direction; implementation pending |
| Multifactor authentication, prioritizing privileged accounts and affiliated external users | Approved direction; implementation pending |
| Account onboarding, credential changes and recovery | To be defined |

The login form submits credentials to `AccountController`. `LegacySignInService` verifies the password using `LegacyAccountReader`. Successful authentication issues a cookie containing the account ID and username. See [sign-in](sign-in.md).

## Business rules and access

- Password verification preserves the existing hash, even when verification recommends rehashing.
- Invalid credentials return a generic error. Protected MVC pages require an authenticated identity.
- Login and logout use anti-forgery validation. Logout requires authentication.
- Authorization independently determines which operations and records an authenticated account can access.
- Apply the approved enhanced authentication direction in [Security and authorization](../architecture/04-security.md) as account security features are developed.

## Data and module dependencies

The existing `AspNetUsers` table supplies account and password hash data. Identity uses Infrastructure for account lookup and Web for the session. [Authorization](../authorization/README.md) consumes the account ID and [Access Administration](../access-administration/README.md) manages permissions.

## Requirements to confirm

Account creation, deactivation, password recovery, authentication and session policies, and access arrangements for affiliated users including principals, crew and clients.
