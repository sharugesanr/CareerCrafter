# Bootstrapping the First Admin Account (Phase 1 / T7)

`AuthService.RegisterAsync` only ever creates `JobSeeker` or `Employer` accounts — there is no
self-service way to create an `Admin` user, and that's intentional. Admin creation should never
be exposed as a public API endpoint (that would let anyone who finds the endpoint grant
themselves platform-wide access). Instead, promote an existing account by hand:

## Steps

1. Register a normal account through the app as you would any user — via the frontend's
   Register page, or `POST /api/v1/auth/register` with `"role": "JobSeeker"` (role doesn't
   matter, it gets overwritten in step 2). Use the email you want the admin to log in with.
2. Run `docs/seed-admin.sql` against the database (Azure Data Studio / SSMS / `sqlcmd`),
   substituting the email you registered in step 1:

   ```sql
   UPDATE Users SET Role = 'Admin' WHERE Email = 'the-email-you-registered@example.com';
   ```

3. Log in again (or re-request a token) — the JWT's `Role` claim is set at login time from the
   `Users.Role` column, so the next login issues a token with `Admin` in it and
   `[Authorize(Roles = "Admin")]` endpoints (the whole `AdminController`) become accessible.

## Why not an API endpoint or a seed migration?

- An endpoint that creates Admins needs its own bootstrap-secret/allowlist problem solved
  first — not worth building for what is, in practice, a rare one-time action per environment.
- A data-seeding EF Core migration would either hardcode a password hash (bad — same hash in
  every environment) or need interactive input (migrations aren't meant to be interactive).

Promote-via-SQL is the standard way most systems bootstrap their first privileged account, and
it requires direct database access, which is exactly the level of trust an Admin-creation
action should require.
