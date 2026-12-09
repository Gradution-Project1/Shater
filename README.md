# Shater

Shater is a parental-control learning platform for children. This repository holds the
**backend** (Sprint 1: accounts, parental approval, child profiles) built with Clean
Architecture + CQRS in .NET 10.

A Flutter parent app that consumes this API lives in a separate repository.

## Live API

| | |
| --- | --- |
| Base URL | <https://shater.runasp.net> |
| Swagger UI | <https://shater.runasp.net/swagger> |
| Health check | `GET /` → `Shater API is running` |

Endpoint reference for the app team:
[`docs/api/sprint-1-endpoints.md`](docs/api/sprint-1-endpoints.md) —
with the committed OpenAPI snapshot and an importable Postman collection.

Deployment details, re-deploy steps and the post-deploy smoke test are documented in
[`docs/deployment/monsterasp-free-hosting.md`](docs/deployment/monsterasp-free-hosting.md).
Every push to `develop` deploys automatically through
[`.github/workflows/deploy-api.yml`](.github/workflows/deploy-api.yml), so the hosted site
tracks the integration branch; `main` is the end-of-sprint release snapshot.

## What Sprint 1 covers

| Use case | Endpoints |
| --- | --- |
| Register / login / refresh / logout | `POST /api/auth/register`, `/login`, `/refresh`, `/logout` |
| Parental consent | `GET /api/parent/approval-content`, `POST /api/parent/approval` |
| Child profiles (max 3 per parent) | `GET/POST /api/parent/children`, `GET/PUT /api/parent/children/{childId}` |

Business rules enforced by the application layer:

- A parent must approve the consent content before any child profile can be created (`403`).
- A parent can hold at most three child profiles (`409`).
- Birthdates are truncated to the first day of the month and may not be in the future (`422`).

## Architecture

```
Src/
├─ Shater.API/                          host: composition root, auth, Swagger
├─ Modules/User/
│  ├─ Module.User.Domain/               entities and enums
│  ├─ Module.User.Application/          use cases (one folder per feature), Result<T>, repository interfaces
│  ├─ Module.User.Infrastructure/       EF Core, Identity, JWT, repositories, migrations
│  └─ Module.User.PublicAPI/            controllers and HTTP status mapping
```

Conventions worth knowing before you change code:

- Each use case owns a folder under `Features/<Feature>/` containing its contracts,
  service interface and implementation.
- Failures travel as `Result<T>` with a domain `Error`; controllers translate them into
  RFC 9110 `ProblemDetails`. Model binding uses the framework default — there is no
  `InvalidModelStateResponseFactory`.
- Writes are staged with `Add`/`Update` on the repository and persisted exactly once per
  use case through `SaveChangesAsync`. There is no `UnitOfWork` abstraction.
- Every table lives in the `user` schema; the migration history table is
  `user.__EFMigrationsHistory`.

## Run locally

Requirements: .NET 10 SDK, SQL Server (LocalDB is fine), `dotnet-ef`.

```powershell
# 1. apply migrations
$env:SHATER_CONNECTION_STRING = 'Server=(localdb)\MSSQLLocalDB;Database=ShaterDB;Trusted_Connection=True;TrustServerCertificate=True'
dotnet ef database update --project Src\Modules\User\Module.User.Infrastructure --startup-project Src\Shater.API

# 2. seed the parental consent reference data
sqlcmd -S "(localdb)\MSSQLLocalDB" -d ShaterDB -I -b -i deploy\seed-approval-content.sql

# 3. run
dotnet run --project Src\Shater.API --urls http://localhost:6200
```

Swagger is then available at <http://localhost:6200/swagger>.

> Port 5199 (the launch profile default) falls inside a Windows excluded port range on some
> machines — use an explicit `--urls` value if the app refuses to bind.

The JWT signing key is read from `Jwt:SecretKey`. Locally it comes from
`appsettings.Development.json`; in production from the git-ignored
`appsettings.Production.json` (see `appsettings.Production.example.json`).

## Database documentation

The unified schema reference lives in
[`docs/database/unified/unified-database-schema.md`](docs/database/unified/unified-database-schema.md).

## Known gaps (tracked in the sprint backlog)

- S1-02 email verification: registration currently leaves the account `pending`, so a
  freshly registered user cannot log in until the status is set to `Active`.
- S1-11 encryption baseline: TLS is terminated by the host, but the at-rest/CI checks are
  not implemented.
- No automated test project yet; the deploy workflow builds but does not run tests.
