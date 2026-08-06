# Security Configuration (Phase 1 / T1)

`appsettings.json` no longer holds real secrets — every sensitive key was blanked out
(`ConnectionStrings:DefaultConnection`, `JwtSettings:SecretKey`, `EmailSettings:SenderEmail`,
`EmailSettings:SenderPassword`, `FileStorage:AzureBlob:ConnectionString`). The app fails fast at
startup with a clear `InvalidOperationException` if `JwtSettings:SecretKey` is missing, rather
than silently running with an empty signing key.

ASP.NET Core's configuration system merges values from multiple sources, later sources win:
`appsettings.json` → `appsettings.{Environment}.json` → **User Secrets** (Development only) →
**environment variables** → command-line args. That's what makes the setup below work without
any code changes.

## Local development — use User Secrets

Never put real secrets in `appsettings.Development.json` (it's a tracked file). Use the
built-in User Secrets store instead — it lives outside the repo, at
`%APPDATA%\Microsoft\UserSecrets\<id>\secrets.json` on Windows, and is already wired up: the
`CareerCrafter.API.csproj` now has a `<UserSecretsId>` so these commands work immediately from
the `CareerCrafter.API` folder.

```bash
cd CareerCrafter.API

dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=CareerCrafterDB;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet user-secrets set "JwtSettings:SecretKey" "CareerCrafter@HexawareSecretKey2026!"
dotnet user-secrets set "EmailSettings:SenderEmail" "careercrafter.portal@gmail.com"
dotnet user-secrets set "EmailSettings:SenderPassword" "loodzbmtfzkslsla"
```

(Those are the same values that used to sit in `appsettings.json` — moving them to User Secrets
doesn't change local behavior at all, it just gets them out of source control. Rotate the SMTP
app password and JWT key next since they were previously committed to git history.)

Run `dotnet user-secrets list` to confirm what's set. `dotnet run` / F5 in Visual Studio pick
these up automatically in the `Development` environment — no other change needed.

## Azure deployment — App Service Configuration or Key Vault

In Azure, the same keys become **Application Settings** on the App Service (Configuration →
Application settings), using `__` (double underscore) instead of `:` for nested keys:

| Setting name | Maps to |
|---|---|
| `ConnectionStrings__DefaultConnection` | `ConnectionStrings:DefaultConnection` |
| `JwtSettings__SecretKey` | `JwtSettings:SecretKey` |
| `EmailSettings__SenderEmail` | `EmailSettings:SenderEmail` |
| `EmailSettings__SenderPassword` | `EmailSettings:SenderPassword` |
| `FileStorage__Provider` | `FileStorage:Provider` (set to `AzureBlob` once a Storage Account exists) |
| `FileStorage__AzureBlob__ConnectionString` | `FileStorage:AzureBlob:ConnectionString` |
| `Cors__AllowedOrigins__0` | `Cors:AllowedOrigins[0]` (the deployed frontend URL) |

For production-grade secret management, point these Application Settings at Key Vault
references (`@Microsoft.KeyVault(SecretUri=...)`) instead of raw values — App Service resolves
them at startup with no code change on our side either way, since we're already reading
everything through `IConfiguration`.

## Non-secret configuration

`Cors:AllowedOrigins`, `FileStorage:Provider`, `FileStorage:AzureBlob:ContainerName`,
`JwtSettings:Issuer/Audience/ExpiryInMinutes`, and `EmailSettings:SmtpHost/SmtpPort/SenderName`
are not sensitive — they can stay in `appsettings.json` / `appsettings.Development.json` as
plain values.
