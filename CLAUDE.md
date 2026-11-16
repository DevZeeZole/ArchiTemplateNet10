# ZeeZoleAI Backend — Development Rules

Architecture overview and setup: see [README.md](README.md). Stage history and decisions: `../Documentation/`.

**Reference implementation.** The **Demo / Notes** module in this project is the working reference for every new
module: `Domain/Models/TableModels/Demo/NotesTblModel.cs` → `NotesConfiguration` → `NotesRepository` → Notes UOWs →
`NotesFactory` → `ApiServer/Controllers/Demo/NotesController.cs`, documented in `docs/apiGuides/Demo/NotesApiGuide.md`.
The original template `E:\POC\Other\ai\TemplateDotnet10CleanArchi` stays read-only; never modify it.

## Rule: documentation format

- All project documentation and development rules are written in **Markdown (`.md`)**, kept in the repo, readable by humans.
- Backend rules live in this file; API guides live in `docs/apiGuides/<Module>/`.
- Do not keep project rules in hidden or tool-specific stores. Add them here.

## Commands

```bash
dotnet tool restore
dotnet build ArchiTemplateNet10.sln

cd ApiServer && dotnet run --launch-profile http     # http://localhost:1313/swagger (Development also writes Infrastructure/Backups/FullDb.sql)

# encrypted API calls (Swagger "Try it out" cannot send encrypted bodies) — run from ArchiTemplateNet10/
node tools/payload.mjs selftest                                      # round trip + tamper check with the configured key
node tools/payload.mjs call POST http://localhost:1313/api/v1/<module>/<x-kebab>/create-<x-kebab> '{"field":"value"}' --token <jwt>
node tools/payload.mjs decrypt '<captured "request" or "response" value>'

# migrations (CodeFirstDbContext is the schema source; configuration comes from the ApiServer host)
dotnet ef migrations add <Name> --project Infrastructure --startup-project ApiServer --context CodeFirstDbContext
dotnet ef database update     --project Infrastructure --startup-project ApiServer --context CodeFirstDbContext

# re-scaffold DbFirstDbContext (run from ApiServer/), then comment out the scaffolded OnConfiguring.
# "Name=..." reads the connection string from configuration (appsettings.json), so it is not typed again.
dotnet ef dbcontext scaffold "Name=ConnectionStrings:DefaultConnectionV2" Microsoft.EntityFrameworkCore.SqlServer --project ../Infrastructure --output-dir Data/Entities --context-dir Data/DbContexts --namespace Infrastructure.Data.Entities --context DbFirstDbContext --use-database-names --no-pluralize --force
```

Connection string name: `ConnectionStrings:DefaultConnectionV2` (database `ZeeZoleAiDb`). `DbFirstDbContextFactory`
(design time) loads `ApiServer/appsettings.json`, `appsettings.<Env>.json`, User Secrets and environment variables explicitly.

## Rule: configuration

- The development connection string and JWT key are kept in `ApiServer/appsettings.json`, like the original template.
  User Secrets or environment variables (`ConnectionStrings__DefaultConnectionV2`, `JwtConfig__Key`) override them when set.
- `NetworkSecurity:PayloadKey` is also in `appsettings.json` (below).
- New required settings are added to `ApiServer/StartupConfig/RequiredConfigurationValidator.cs`.
- CORS origins are configured per environment in `Cors:AllowedOrigins` (empty = no cross-origin access).
- Timestamps are UTC (`DateTime.UtcNow`).

## Rule: network security (API payload encryption)

Full design: `../Documentation/NetworkSecurity.md`.

- Every JSON request and response body under `/api` is AES-256-GCM encrypted by `ApiServer/NetworkSecurity/NetworkSecurityMiddleware`
  (`{"request":"..."}` in, `{"response":"..."}` out, header `X-Payload-Enc: 1`). Controllers, UOWs and DTOs never handle encryption.
- Controllers take the DTO directly: `[FromBody] <X>PatchDto dto`. There is no `ApiRequestDto` / `ApiHandler` / `requestData` envelope.
- Key and flags: `appsettings.json` → `NetworkSecurity:PayloadKey`, `UseEncryptedRequest`, `UseEncryptedResponse`. They must equal
  `payloadKey`, `useEncryptedRequest`, `useEncryptedResponse` in the frontend `src/assets/config/app-base-config.json`.
  Changing them: edit both files with the same values, deploy both, restart the API (NetworkSecurity.md, section 3).
- A refused body is HTTP 400 with a plain envelope (`Invalid payload` / `Encrypted payload required`). Everything else keeps HTTP 200 + `errorCode`.
- Never put sensitive data in URLs or query strings (they are not encrypted); send it in a POST body.
- The activity log holds decrypted bodies: routes that carry chat content or passwords must be redacted in the log.
- A streaming route (SSE) is added to `NetworkSecurityMiddleware.ExcludedPaths` and encrypts each event itself with `HttpNetworkSecurity`.

## Rule: new TblModel given for development

When you are given a newly created `<X>TblModel`, complete it end to end (repository → API) by following **every step below in order**. Copy the existing pattern (reference: **Demo / Notes** in this project, see top of this file). Do not skip steps. Ask only about steps marked *(only if needed)*.

Placeholders: `<X>` PascalCase entity, `<x>` camelCase, `<x-kebab>` kebab-case, `<Module>` module folder, `<module>` route segment, `<Schema>` SQL schema.

### Database
1. Create `Domain/Models/TableModels/<Module>/<X>TblModel.cs`. It inherits `BaseTblModel` (`Domain.Models.TableModels`), has PK `<X>Id`, and uses correct C# types (text = `string`).
2. Create `Infrastructure/Data/DBContextConfigurations/<Module>/<X>Configuration.cs` with `ToTable("<X>", "<Schema>")`, `HasKey`, required/max length, FKs and base columns. Unique indexes use `.HasFilter("[Status] != 3")`.
3. Add `DbSet<<X>TblModel>` and `modelBuilder.ApplyConfiguration(new <X>Configuration());` in `Infrastructure/Data/DbContexts/CodeFirstDbContext.cs` (module `#region`).
4. `dotnet ef migrations add Add<X> ...` (see Commands).
5. `dotnet ef database update ...`
6. Re-scaffold `DbFirstDbContext` (see Commands), then comment out the scaffolded `OnConfiguring`. Put hand-written tweaks in `DbFirstDbContext.Custom.cs`, never in the scaffolded file.
7. Check that `Infrastructure/Data/Entities/<X>.cs` and `DbSet<<X>> <X>` exist with the expected types.

### Domain
8. Create `Domain/Dto/<Module>/<X>PatchDto.cs` (all fields nullable).
9. Create `Domain/IRepository/<Module>/I<X>Repository.cs` (namespace `Domain.IRepository.<Module>`):
   ```csharp
   Task<<X>TblModel> Create<X>Async(<X>TblModel model);
   Task<<X>TblModel> Get<X>ByIdAsync(int <x>Id);
   Task<List<<X>TblModel>> GetAll<X>sAsync();
   Task<<X>TblModel> Update<X>Async(<X>TblModel model);
   Task<bool> Delete<X>Async(int <x>Id);
   ```

### Mapping
10. Add `CreateMap<<X>, <X>TblModel>().ReverseMap();` in `Infrastructure/Profiles/EntityModelMapperProfile.cs`.
11. Add `CreateMap<<X>PatchDto, <X>TblModel>().ReverseMap();` in `Application/Profiles/DtoModelMapperProfile.cs`.

### Repository
12. Create `Infrastructure/Repository/<Module>/<X>Repository.cs` (inject `IMapper` and `DbFirstDbContext`) following the **Repository rules** below.

### Application
13. Create `Application/UOW/<Module>/<X>CreateUow.cs` with `SetInput(<X>PatchDto)` that validates required fields.
14. Create `Application/UOW/<Module>/<X>RetrieveUow.cs` with `SetInput()`.
15. Create `Application/UOW/<Module>/<X>RetrieveByIdUow.cs` with `SetInput(int <x>Id)` that validates `> 0`.
16. Create `Application/UOW/<Module>/<X>UpdateUow.cs` with `SetInput(<X>PatchDto)` that validates `<X>Id > 0` and the required fields.
17. Create `Application/UOW/<Module>/<X>DeleteUow.cs` with `SetInput(int <x>Id)` that validates `> 0`.
18. Create `Application/Factory/FactoryInterface/<Module>/I<X>Factory.cs` with `<x>CreateUowFactory()`, `<x>RetrieveUowFactory()`, `<x>RetrieveByIdUowFactory()`, `<x>UpdateUowFactory()` and `<x>DeleteUowFactory()`.
19. Create `Application/Factory/FactoryImplementation/<Module>/<X>Factory.cs` (inject `I<X>Repository`, `IMapper`, `IUnitOfWork`).

### API
20. Register `services.AddScoped<I<X>Factory, <X>Factory>();` in `ApiServer/StartupConfig/ServiceCollectionExtensions.cs` (Factories region).
21. Register `services.AddScoped<I<X>Repository, <X>Repository>();` in the same file (Repositories region).
22. Add the module segment (if it's a new module) and route class to `ApiServer/Common/ApplicationRoute.cs`:
    ```csharp
    public const string <module> = "/<module>";

    public static class <X>Routes
    {
        public const string <X>RouteRoot = ApplicationRoute.Root + version1 + <module> + "/<x-kebab>";
        public const string Save<X> = "create-<x-kebab>";
        public const string GetAll<X> = "get-all-<x-kebab>";
        public const string Get<X>ById = "get-<x-kebab>-by-id/{<x>Id}";
        public const string Update<X> = "update-<x-kebab>";
        public const string Delete<X>ById = "delete-<x-kebab>";
    }
    ```
23. Create `ApiServer/Controllers/<Module>/<X>Controller.cs` with POST create, GET get-all, GET get-by-id, PUT update and DELETE delete (body `{ <x>Id }`). Copy the `NotesController` shape: try/catch → `ApiResponseDto<object>`, body as `[FromBody] <X>PatchDto <x>PatchDto` (payload encryption is handled by the middleware; see "Rule: network security").
24. *(only if needed)* Add routes to `PermittedRoutes` in `ApiServer/Middleware/TokenValidationMiddleware.cs` for tokenless access. Every route needs a Bearer token by default. For `{param}` routes, add the prefix with a trailing `/`.
25. *(only if needed)* Add idempotent seed data as a step in `Application/UOW/SystemDefaults/SystemDefaultUow.cs` (inject the repository through `SystemDefaultFactory`). `InitializationService` runs it on startup when `StartupSettings:RunSystemDefaults` is `true`.

### Verify & document
26. `dotnet build ArchiTemplateNet10.sln`
27. `dotnet run` (from `ApiServer/`) → with `node tools/payload.mjs call ...` (see Commands): create → get-all → get-by-id → update → delete → get-by-id (expect `isSuccessful:false`). Swagger documents the plain DTOs but cannot send encrypted bodies.
28. Create `docs/apiGuides/<Module>/<X>ApiGuide.md` (copy the `docs/apiGuides/Demo/NotesApiGuide.md` format).
29. Commit, excluding the regenerated `Infrastructure/Backups/FullDb.sql`. Use the development values only for development.

## Repository rules

- **Insert / update: never use the mapper to build or fill the entity.** Assign every field manually.
- Use the mapper **only** for Entity → TblModel when returning.
- Every read filters `Status != 3`.
- Delete = `_context.<X>.Remove(entity)`. `DbFirstDbContext.SaveChangesAsync` converts it to a soft delete (`Status = 3`).
- Every method has `catch (DbUpdateException)` and `catch (Exception)`, both ending in `throw new RepositoryExceptionHandler(...)` (namespace `Application.Handlers`).
- Optional string columns: assign `model.Field ?? string.Empty` (entity columns are non-null).

See `Infrastructure/Repository/Demo/NotesRepository.cs` for the reference implementation.

## Child / detail masters

- Add the FK in the configuration (step 2).
- Add `Get<X>By<Parent>IdAsync` + `<X>RetrieveBy<Parent>IdUow` + route `get-<x-kebab>-by-<parent-kebab>-id/{<parent>Id}`.
- In create/update, check that the parent exists and has `Status != 3`.

## Response conventions

- HTTP status is always `200`. Clients check `isSuccessful` and `errorCode`.
- `errorCode`: `200` success (set by the UOW), `500` validation failure in `SetInput` (controller catch), `3000` repository error, `4000` unknown error inside `RunAsync`, `401` missing or invalid token.
