# ZeeZoleAI Backend

ASP.NET Core (.NET 10) Web API for the ZeeZole Private AI chat POC. Built from `TemplateDotnet10CleanArchi`
with the Biz360 layered layout: **Controller → Factory → Unit of Work (UOW) → Repository → EF Core (SQL Server)**.

Current state (Stage 1 + 1B — Project Foundation and Network Security): no business modules yet. The **Demo / Notes**
reference module (`Demo.Notes` table, `api/v1/demo/notes/*`, `docs/apiGuides/Demo/NotesApiGuide.md`) shows the full
pattern every new module copies. API payload encryption is in place (`ApiServer/NetworkSecurity/`, see
`../Documentation/NetworkSecurity.md`). The status endpoint is `POST api/v1/system/version` (no token; returns the API name, version and environment), which the
frontend calls at startup to confirm the backend is reachable. Modules are added stage by stage (see `../Documentation/`).

---

## Solution layout

```
ArchiTemplateNet10.sln
├── Domain/          Contracts only: BaseTblModel, ResultDto<T>, enums, IRepository/<Module>, logging/context abstractions
├── Application/     BaseUOW (transaction + error envelope), IUnitOfWork, exception handlers, UOW/Factory per module
├── Infrastructure/  EF Core: CodeFirstDbContext (migrations), DbFirstDbContext (+ .Custom.cs), repositories,
│                    UnitOfWork, file loggers, DbFirstDbContextFactory (design time)
├── ApiServer/       Host: controllers, ApplicationRoute, ApiResponseDto, JWT, middleware,
│                    NetworkSecurity (AES-256-GCM payload encryption middleware),
│                    StartupConfig (DI, CORS, required-configuration validation, InitializationService)
└── tools/payload.mjs  Node test tool for encrypted API calls (no packages)
```

Conventions (routes, envelopes, error codes, repository rules) are in [CLAUDE.md](CLAUDE.md).

---

## Getting started

Prerequisites: .NET SDK 10.0.101+ and a reachable SQL Server.

```bash
dotnet tool restore
dotnet build ArchiTemplateNet10.sln
cd ApiServer && dotnet run --launch-profile http        # http://localhost:1313/swagger
```

The development connection string and JWT key are in `ApiServer/appsettings.json`. The API stops at startup with a
list of missing keys if a required setting is empty.
`ZeeZoleAiDb` is created in Stage 2; until then startup prints `Database is not reachable` (non-fatal).

---

## Configuration

| Key | Where | Purpose |
|---|---|---|
| `ConnectionStrings:DefaultConnectionV2` | `appsettings.json` (override: env `ConnectionStrings__DefaultConnectionV2`) | SQL Server, database `ZeeZoleAiDb` |
| `JwtConfig:Key` | `appsettings.json` (override: env `JwtConfig__Key`), min 32 chars | JWT signing key |
| `JwtConfig:Issuer` / `Audience` | `appsettings.json` | JWT validation |
| `NetworkSecurity:PayloadKey` | `appsettings.json` (not a secret: shared with the browser app) | AES-256 payload key, Base64 of 32 bytes. Must equal `payloadKey` in the frontend `app-base-config.json` |
| `NetworkSecurity:UseEncryptedRequest` / `UseEncryptedResponse` | `appsettings.json` | Payload encryption on/off (normal: `true`). Must match the frontend `app-base-config.json` |
| `Cors:AllowedOrigins` | `appsettings.<Environment>.json` or env `Cors__AllowedOrigins__0` | Browser origins allowed. Development: `http://localhost:4200`, `http://localhost:2200`. Base/Production: none |
| `Logging:*` | `appsettings*.json` | Activity / DB-change log folders and sections |
| `StartupSettings:GenerateDbScriptBackup` | Development only | Regenerates `Infrastructure/Backups/FullDb.sql` (in the source tree) on startup. Ignored outside the Development environment and when the source tree is not present (published / IIS), so a deployment never writes it |
| `StartupSettings:RunSystemDefaults` | `appsettings.json` (`true`) | `true`: runs `SystemDefaultUow` (idempotent seed data) once on every API start, after the DB connection check. `false` (or missing): skipped |

- **Development**: the values in `appsettings.json` are used as they are, like the original template.
- **Override** (optional, e.g. another server or production): User Secrets (`UserSecretsId` in `ApiServer.csproj`, shared
  with `Infrastructure.csproj`) or environment variables take precedence over `appsettings.json`.
- Required keys are checked by `ApiServer/StartupConfig/RequiredConfigurationValidator.cs` (including the payload key format).

### Payload encryption

Every JSON body under `/api` is encrypted (`{"request":"..."}` / `{"response":"..."}`, header `X-Payload-Enc: 1`).
Swagger documents the plain DTOs but cannot send encrypted bodies; use the test tool from the ArchiTemplateNet10 folder:

```bash
node tools/payload.mjs selftest                                                     # round trip + tamper check with the configured key
node tools/payload.mjs call POST http://localhost:1313/api/v1/system/version '{"clientVersion":"tool"}'
node tools/payload.mjs decrypt '<captured value>'
```

Changing the key or flags: see `../Documentation/NetworkSecurity.md`, section 3.

### Two DbContexts

| Context | Built from | Used for | Design-time configuration |
|---|---|---|---|
| `CodeFirstDbContext` | `<X>TblModel` + `<X>Configuration` | `dotnet ef migrations` only | ApiServer host (`Program.cs`) |
| `DbFirstDbContext` | Scaffolded from the migrated DB (`Data/Entities`) | All runtime reads and writes | `DbFirstDbContextFactory`: loads appsettings, environment file, User Secrets and env vars explicitly |

`DbFirstDbContext.Custom.cs` stamps `Status`, `CreatedBy`, `LastModifiedBy`, `Sys_DateCreated`, `Sys_DateLastModified` (UTC),
turns `Remove()` into a soft delete (`Status = 3`) and writes a per-entity change log.

### Request flow

```
POST /api/v1/<module>/<x-kebab>/create-<x-kebab>   { "request": "<encrypted XPatchDto>" }   X-Payload-Enc: 1
  → CORS → NetworkSecurityMiddleware (decrypts the body to plain JSON)
  → RequestLoggingMiddleware → TokenValidationMiddleware (Bearer JWT unless the route is in PermittedRoutes)
  → Controller: [FromBody] XPatchDto → Factory → UOW.SetInput() → UOW.RunAsync()
  ← { data, isSuccessful, errorCode, message, errorMessage }   // HTTP 200; encrypted by the middleware
  ← { "response": "<encrypted envelope>" }                     X-Payload-Enc: 1
```
