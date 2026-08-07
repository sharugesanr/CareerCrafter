# Bootstrapping the First Platform Admin Account (Phase 1 / T7)

> **Renamed in the Enterprise Architecture Refactor, Phase 2:** the role is now `PlatformAdmin`
> (was `Admin`). Any account already promoted to `Admin` before this phase is automatically
> renamed by migration `20260807130000_RenameAdminRoleToPlatformAdmin`. Everything below uses
> the new name.

`AuthService.RegisterAsync` only ever creates `JobSeeker` accounts, and `RegisterOrganizationAsync`
only ever creates `OrganizationAdmin` accounts — there is no self-service way to create a
`PlatformAdmin` user, and that's intentional. Platform Admin represents CareerCrafter itself (the
only authority that can approve/reject/suspend organizations), so its creation should never be
exposed as a public API endpoint (that would let anyone who finds the endpoint grant themselves
platform-wide access). Instead, promote an existing account by hand:

## Steps

1. Register a normal Job Seeker account through the app — via the frontend's Register page, or
   `POST /api/v1/auth/register`. Use the email you want the Platform Admin to log in with.
2. Run `docs/seed-admin.sql` against the database (Azure Data Studio / SSMS / `sqlcmd`),
   substituting the email you registered in step 1:

   ```sql
   UPDATE Users SET Role = 'PlatformAdmin' WHERE Email = 'the-email-you-registered@example.com';
   ```

3. Log in again (or re-request a token) — the JWT's `Role` claim is set at login time from the
   `Users.Role` column, so the next login issues a token with `PlatformAdmin` in it and
   `[Authorize(Roles = "PlatformAdmin")]` endpoints (the whole `AdminController`, and future
   Platform Admin organization-verification endpoints) become accessible.

## Why not an API endpoint or a seed migration?

- An endpoint that creates Platform Admins needs its own bootstrap-secret/allowlist problem
  solved first — not worth building for what is, in practice, a rare one-time action per environment.
- A data-seeding EF Core migration would either hardcode a password hash (bad — same hash in
  every environment) or need interactive input (migrations aren't meant to be interactive).

Promote-via-SQL is the standard way most systems bootstrap their first privileged account, and
it requires direct database access, which is exactly the level of trust a Platform-Admin-creation
action should require.
