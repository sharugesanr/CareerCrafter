-- Promotes an already-registered user to the Admin role.
-- See docs/admin-bootstrap.md for the full process — register a normal account
-- through the app FIRST, then run this against that account's email.
--
-- Usage: replace the email below, then run against the CareerCrafterDB database.

DECLARE @AdminEmail NVARCHAR(150) = 'the-email-you-registered@example.com';

UPDATE Users
SET Role = 'Admin'
WHERE Email = @AdminEmail;

-- Verify the change:
SELECT UserId, FullName, Email, Role, CreatedAt
FROM Users
WHERE Email = @AdminEmail;
