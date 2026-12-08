# Deploying Shater API on MonsterASP.NET (free plan)

The Sprint 1 backend is deployed and running on the free **MonsterASP.NET** plan:

| Item | Value |
| --- | --- |
| Public URL | <https://shater.runasp.net> |
| Health check | `GET /` → `Shater API is running` |
| Swagger UI | <https://shater.runasp.net/swagger> |
| Runtime | ASP.NET Core on .NET 10, IIS 10, in-process hosting |
| Database | SQL Server 2025 Express, database `db86211`, schema `user` |
| Hosting limits | 1 site, 5 GB disk, 256 MB RAM, 1 GB MSSQL |

> The hostname `site115737.siteasp.net` is the MonsterASP **FTP server name**, not the
> website. Requests to it hit the provider's shared landing page — always test against
> `shater.runasp.net`.

## What is deployed

- The whole solution published in `Release` configuration as a framework-dependent app
  (`dotnet publish -c Release`), uploaded over FTPS into the site's `wwwroot`.
- `appsettings.Production.json` with the real connection string and a strong JWT secret.
  **This file is git-ignored** — see `appsettings.Production.example.json` for the shape.
- The three EF Core migrations applied to the hosted database
  (`InitialCreate`, `AddParentApprovals`, `RemoveParentalConsent`).
- The active parental consent content (`ApprovalContents.Id = 11111111-1111-1111-1111-111111111111`,
  version `v1`), seeded manually because it is reference data, not a migration artifact.

## Reference (seed) data on the hosted database

Checked directly against the hosted `db86211` database:

| Table | Content |
| --- | --- |
| `user.__EFMigrationsHistory` | `InitialCreate`, `AddParentApprovals`, `RemoveParentalConsent` |
| `user.ApprovalContents` | exactly 1 active row — `Parental Consent`, version `v1` |
| `user.Roles` | empty (Sprint 1 has no role-based authorization) |
| `user.Users` | empty — test accounts are deleted after every smoke run |

So the only seed data is the consent document. It is **not** created by EF migrations; it is
applied with [`deploy/seed-approval-content.sql`](../../deploy/seed-approval-content.sql),
which is idempotent (re-running updates the same row and deactivates any other version).
If you point the API at a fresh database, run the migrations and then that script — otherwise
`GET /api/parent/approval-content` answers `404` and no parent can give consent, so no child
profile can be created.

Business roles are deliberately not seeded: parents are ordinary `Users` rows, and the
`parentId` used by the approval and child endpoints comes from the JWT `sub` claim.


## Prerequisites

- .NET 10 SDK
- Entity Framework Core CLI (`dotnet tool install --global dotnet-ef`)
- `sqlcmd` (ships with the SQL Server tools / SSMS)
- An FTP/FTPS client — the deploy steps below use `curl`, which is bundled with Windows

## First-time setup

1. Create a website and an MSSQL database in the MonsterASP control panel.
2. Copy the connection string and FTP credentials from
   **Websites → your site → Deploy**.
3. Create `Src/Shater.API/appsettings.Production.json` (not committed):

   ```powershell
   Copy-Item 'Src/Shater.API/appsettings.Production.example.json' `
             'Src/Shater.API/appsettings.Production.json'
   ```

   Fill in the connection string and generate a 64-byte secret:

   ```powershell
   $bytes = New-Object byte[] 64
   $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
   $rng.GetBytes($bytes); $rng.Dispose()
   [Convert]::ToBase64String($bytes)
   ```

4. Apply the migrations to the hosted database:

   ```powershell
   $env:SHATER_CONNECTION_STRING = '<connection string>'
   dotnet ef database update `
     --project Src\Modules\User\Module.User.Infrastructure `
     --startup-project Src\Shater.API
   ```

5. Seed the consent content:

   ```powershell
   sqlcmd -S <host> -U <user> -P <password> -d <database> -I -C -b -i deploy/seed-approval-content.sql
   ```

6. Publish and upload (see below).

## Deploying a new version

```powershell
# 1. publish
dotnet publish Src\Shater.API -c Release -o out\publish --nologo

# 2. upload (takes the site offline, uploads, brings it back)
./deploy/upload.ps1 -SourcePath out\publish `
  -FtpServer site115737.siteasp.net -FtpUser site115737 -FtpPassword '<password>'
```

`deploy/upload.ps1` is the same script CI runs, and it encodes the rules that matter:

1. Upload `app_offline.htm` into `wwwroot` and wait until `/` stops answering with
   `Shater API is running`.
2. Upload every file **except** `web.config`.
3. Upload `web.config` last, then delete `app_offline.htm`.
4. Poll `/` until it answers `Shater API is running` again.

**A running .NET app locks its own DLLs**, so skipping step 1 fails with
`550 … file in use`.

Minimal `curl` equivalent for a single file:

```powershell
curl.exe -sS --ssl-reqd --insecure --ftp-create-dirs `
  --user "<login>:<password>" --upload-file "<local file>" `
  "ftp://<ftp server>/wwwroot/<relative path>"
```

Delete with a pre-transfer quote:

```powershell
curl.exe -sS --ssl-reqd --insecure --user "<login>:<password>" `
  -Q "DELE /wwwroot/app_offline.htm" "ftp://<ftp server>/"
```

## Continuous deployment (GitHub Actions)

Every push to **`develop`** deploys to `shater.runasp.net`, so the hosted site always tracks
the integration branch and the team can demo unfinished-but-working slices.
The workflow [`deploy-api.yml`](../../.github/workflows/deploy-api.yml) runs on
push to `develop` (or manually from the Actions tab) and:

1. restores, builds in `Release` and publishes the API;
2. generates `appsettings.Production.json` **inside the runner** from repository secrets;
3. calls `deploy/upload.ps1`, which stops the site, uploads over FTPS and restarts it.

`main` is the release snapshot at the end of a sprint: nothing deploys from it, so promoting
`develop` → `main` is purely a history/acceptance step and does not touch the server.

What this means in practice:

- A merge into `develop` (through a PR) is a deployment. A failing **build** stops the
  workflow before anything is uploaded, so the live site keeps the previous build.
- Code that compiles but is logically broken **will** reach the demo site. Keep `develop`
  green, and add tests to the workflow once a test project exists.
- Concurrent merges are serialised by the `deploy-api` concurrency group; each deploy runs
  to completion instead of racing.
- The upload is a full overwrite of the publish folder (≈70 files), not an incremental sync:
  the server has no git checkout, it only receives binaries. That is why the site is taken
  offline for the ~30–60 s the transfer needs.
- Manual deploys are possible at any time: **Actions → Deploy API → Run workflow**
  (with the branch selector set to `develop`).

Required repository secrets:

| Secret | Value |
| --- | --- |
| `FTP_SERVER` | `site115737.siteasp.net` |
| `FTP_USERNAME` | `site115737` |
| `FTP_PASSWORD` | FTP password from **Websites → Deploy** |
| `DB_CONNECTION_STRING` | hosted SQL Server connection string |
| `JWT_SECRET_KEY` | 64-byte random value, base64 encoded |

Set them from the CLI (or **Settings → Secrets and variables → Actions**):

```powershell
gh secret set FTP_SERVER --body 'site115737.siteasp.net'
gh secret set FTP_USERNAME --body 'site115737'
gh secret set FTP_PASSWORD --body '<ftp password>'
gh secret set DB_CONNECTION_STRING --body '<connection string>'
gh secret set JWT_SECRET_KEY --body '<base64 secret>'
```

Notes:

- Changing `JWT_SECRET_KEY` invalidates every existing access/refresh token; users simply
  log in again.
- The hosted database is **not** touched by the workflow. Migrations and seed data are
  applied from a developer machine on purpose (see below).
- If a deploy fails halfway, the site may stay offline. Re-run the workflow or delete
  `app_offline.htm` from the FTP root to restore the previous build.


## Production configuration notes

`Program.cs` is written so the same build runs locally and on IIS:

- `UseForwardedHeaders()` (`X-Forwarded-For` / `X-Forwarded-Proto`) runs first, because IIS
  terminates TLS. This keeps `Request.Scheme` and the stored approval IP correct.
- There is no `UseHttpsRedirection()`, so nothing loops behind the proxy.
- Swagger is enabled in every environment so the deployed API can be explored during the
  course demo or defence.
- The JWT secret, issuer and audience are read from configuration; the app refuses to start
  if the secret is missing, instead of silently using a weak key.
- HTTPS is provided by IIS with a free `*.runasp.net` certificate.

## Post-deploy smoke test

Run these against the public URL (a `parent` account is required for the last four):

| Step | Request | Expected |
| --- | --- | --- |
| 1 | `GET /` | `200 Shater API is running` |
| 2 | `GET /swagger/v1/swagger.json` | `200` OpenAPI document |
| 3 | `POST /api/auth/register` | `200` with access + refresh tokens |
| 4 | `POST /api/auth/login` | `200` with tokens |
| 5 | `GET /api/parent/approval-content` | `200` consent content |
| 6 | `POST /api/parent/approval` `{ "contentId": "…", "decision": "approved" }` | `200 approved` |
| 7 | `POST /api/parent/children` (4th child) | `409 ChildProfile.LimitReached` |
| 8 | `POST /api/parent/children` (future birthdate) | `422 ChildProfile.InvalidBirthdate` |
| 9 | `POST /api/parent/children` before approval | `403 ChildProfile.ApprovalRequired` |
| 10 | `POST /api/auth/refresh`, then `POST /api/auth/logout` | `200`, then `200` |
| 11 | `GET /api/parent/children` without a token | `401` |

Delete the test accounts afterwards:

```sql
-- run in a transaction and commit only what you saw in the SELECT
DELETE cp FROM [user].[ChildProfiles]      cp WHERE cp.ParentId IN (SELECT Id FROM [user].[Users] WHERE Email LIKE 'prod.%');
DELETE pa FROM [user].[ParentApprovals]    pa WHERE pa.ParentId IN (SELECT Id FROM [user].[Users] WHERE Email LIKE 'prod.%');
DELETE s  FROM [user].[UserSessions]       s  WHERE s.UserId    IN (SELECT Id FROM [user].[Users] WHERE Email LIKE 'prod.%');
DELETE t  FROM [user].[UserTokens]         t  WHERE t.UserId    IN (SELECT Id FROM [user].[Users] WHERE Email LIKE 'prod.%');
DELETE t  FROM [user].[EmailVerificationTokens] t WHERE t.UserId IN (SELECT Id FROM [user].[Users] WHERE Email LIKE 'prod.%');
DELETE t  FROM [user].[PasswordResetTokens] t  WHERE t.UserId   IN (SELECT Id FROM [user].[Users] WHERE Email LIKE 'prod.%');
DELETE t  FROM [user].[UserClaims]         t  WHERE t.UserId    IN (SELECT Id FROM [user].[Users] WHERE Email LIKE 'prod.%');
DELETE t  FROM [user].[UserLogins]         t  WHERE t.UserId    IN (SELECT Id FROM [user].[Users] WHERE Email LIKE 'prod.%');
DELETE t  FROM [user].[UserRoles]          t  WHERE t.UserId    IN (SELECT Id FROM [user].[Users] WHERE Email LIKE 'prod.%');
DELETE u  FROM [user].[Users]              u  WHERE u.Email LIKE 'prod.%';
```

## Known limitations on the free plan

- **Cold start**: 256 MB RAM means the app is unloaded after idling. Open
  <https://shater.runasp.net/> a few minutes before a demo or defence.
- **LocalDB is not available remotely** — the hosted SQL Server database replaces it.
- **No background jobs / long requests** — publish-time operations must stay inside a
  request.
- **Email verification is not implemented yet (S1-02)**, so a freshly registered account
  stays `pending` and cannot log in until its status is set to `Active` in SQL. Until that
  task lands, demos must activate the account manually:

  ```sql
  UPDATE [user].[Users] SET Status = 'Active' WHERE Email = '<email>';
  ```

- **Single instance, no staging slot** — deploy to the same site the demo uses, ideally in
  a quiet window.

## Troubleshooting

| Symptom | Cause / fix |
| --- | --- |
| `550 … file in use` during upload | The app is still running. Upload `app_offline.htm`, wait for it to take effect, retry. |
| `/` shows the MonsterASP marketing/status page | You are hitting `site115737.siteasp.net`. Use `shater.runasp.net`. |
| `500.30` after upload | App failed to start — usually a missing `appsettings.Production.json` (no JWT secret) or the wrong .NET runtime version. Restore `app_offline.htm`, fix the file, upload again. |
| `GET /api/parent/approval-content` returns `404` | Consent content is missing from that database. Run `deploy/seed-approval-content.sql`. |
| Login returns `401` right after registration | Expected: the account is `pending` until S1-02 exists. Activate it in SQL. |
| TLS errors from `curl`/WebClient | The free host uses a `*.runasp.net` certificate; use `--insecure` only for FTPS uploads to the FTP host. |
