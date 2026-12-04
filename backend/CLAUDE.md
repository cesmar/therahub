# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

**TheraHub** is a multi-tenant SaaS platform for psychology practices to manage their patients, scheduling, and clinical records. The tenant is the `Practice`, which can have one or more psychologists. Practices never see each other's data.

- **Solo developer:** Carlos (senior .NET + Angular fullstack freelancer)
- **Pilot client:** One practice with one psychologist, financing initial development
- **Goal:** Scale to multiple paying practices after MVP

---

## Commands

```bash
# Build the solution
dotnet build

# Run the API (HTTP on localhost:5084)
dotnet run --project src/TheraHub.Api/TheraHub.Api.csproj

# Run with HTTPS profile (localhost:7133)
dotnet run --project src/TheraHub.Api/TheraHub.Api.csproj --launch-profile https

# Run all tests
dotnet test

# Run a single test project
dotnet test tests/<TestProjectName>/<TestProjectName>.csproj

# Restore packages
dotnet restore

# Format code
dotnet format
```

---

## Architecture

The project follows **Clean Architecture** with four layers. Dependencies flow inward: `Api → Infrastructure → Application → Domain`.

```
src/
  TheraHub.Domain/         # Entities, value objects, domain rules
  TheraHub.Application/    # Use cases, abstractions, validation pipeline
  TheraHub.Infrastructure/ # Mediator implementation, EF Core, infrastructure services
  TheraHub.Api/            # ASP.NET Core 10 Web API, controllers, DI wiring
tests/                     # Test projects (no test projects created yet — directory is a placeholder)
```

### Key architectural decisions

- **No MediatR** — avoided due to commercial licensing from v13. The custom mediator is intentional and must be preserved.
- **Modular monolith** — not microservices. Do not suggest splitting into separate services.
- **Vertical slices by feature** inside the Application layer — each feature/module has its own folder.
- **SQL Server only** — no portability to other engines is planned. EF Core is the default data access; Dapper is allowed for read-only reports.
- **DB-first** — the schema lives in the DbUp repo/folder outside this repo (database `db_dev_therahub`). There are no EF migrations: never run `dotnet ef migrations` or `dotnet ef database update`. `Microsoft.EntityFrameworkCore.Design`/`.Tools` stay only for `dotnet ef dbcontext scaffold` as a reference (never commit scaffolded code).
- **Tables without `PracticeId`** (ClinicalRecord, InformedConsent, EmergencyContact, SystemMember, SystemPsychologist) are always read through their `ClientSystem`.
- **Connection string** comes from user-secrets, never from committed files: `dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<connection string>" --project src/TheraHub.Api`. Never print, log or commit connection strings.

---

## Multi-Tenancy (Critical)

Multi-tenancy is **row-level isolation** using a `PracticeId` discriminator on every tenant-scoped entity. This is a core invariant — never omit it.

- **`Practice`** (`TheraHub.Domain/Entities/Practice.cs`) is the tenant entity — referred to as "Tenant" in planning/issues, but the actual class name is `Practice`. A Practice has N psychologists; filtering by psychologist is done in handlers, not in global filters.
- **`ITenantEntity`** (`TheraHub.Domain/Common/ITenantEntity.cs`, `int PracticeId { get; }`) marks every tenant-scoped entity (`AppUser`, `Psychologist`, ...). `Practice` is the tenant itself and does not implement it.
- **Named query filters are applied automatically, in a loop.** `TheraHubDbContext.OnModelCreating` loops over all root entity types and invokes a generic method (by reflection) that adds:
  - `"Tenant"` for every `ITenantEntity`: `PracticeId == CurrentPracticeId`.
  - `"SoftDelete"` for every `BaseAuditableEntity`: `!IsDeleted`.
  - `Practice` gets an explicit `HasQueryFilter("Tenant", p => p.Id == CurrentPracticeId)` (its primary key is the tenant id) plus the automatic `"SoftDelete"`.
  - **Adding a new tenant-scoped entity needs no filter wiring**: implement `ITenantEntity`, derive from `BaseAuditableEntity`, and write a parameterless `IEntityTypeConfiguration<T>` (picked up by `ApplyConfigurationsFromAssembly`). Never call an unnamed `HasQueryFilter(...)` in a configuration: EF Core does not allow mixing named and unnamed filters on one entity.
- **`CurrentPracticeId` must live on the DbContext.** `TheraHubDbContext` exposes `public int CurrentPracticeId => _currentTenant.PracticeId;` and the filters reference it. EF Core caches the built model across requests, so a filter that captures an injected `ICurrentTenant` directly gets permanently bound to whichever DbContext instance built the model first (a real bug we hit and fixed). A filter rooted at a member access on the DbContext type itself is rebound to the actual current instance at query time. The filter expressions use `EF.Property<T>(e, "...")` so they carry no cast to the interface.
- **`ICurrentTenant`** (`Application/Abstractions/Tenancy/ICurrentTenant.cs`) exposes `PracticeId`. `Infrastructure/Services/CurrentTenant.cs` reads it from `ICurrentUser.PracticeId` and returns `-1` when there is no user, so tenant-filtered queries return nothing instead of throwing. It is safe outside a request (e.g. in background jobs).
- **`IgnoreQueryFilters(["Tenant"])`** is only for lookups that happen before a practice is known (login, loading the dev user) and for background jobs. Keep `"SoftDelete"` active unless you really need deleted rows.
- **`ICurrentUser`** (`Application/Abstractions/Authentication/ICurrentUser.cs`): `AppUserId`, `UserName`, `PracticeId`, `PsychologistId`, `IsAuthenticated`. It never throws. No roles until #21.
  - Non-Development: `CurrentUser` reads the JWT claims (`sub`/`NameIdentifier`, `name`, `practiceId`, `psychologistId`). Until #21 there are no claims, so it is anonymous.
  - Development: `DevCurrentUser` returns the `DevUserContext` singleton, loaded **once at startup** by `LoadDevUserAsync` (after `Build()`, before `Run()`) with a dedicated scope and `IgnoreQueryFilters(["Tenant"])`. The user name comes from `DevUser:UserName` in `appsettings.Development.json` (git-ignored; value `psicologa.dev`). The API fails to start with a clear message if the key or the user is missing. It is not resolved per request, which avoids a DbContext ↔ current user cycle.
- **Never expose cross-tenant data** — all queries must go through the filters above, or be scoped by `PracticeId` explicitly for non-tenant-scoped lookups.
- **`dotnet run` applies `launchSettings.json`**, which sets `ASPNETCORE_ENVIRONMENT=Development` and overrides the shell variable. To test another environment use `--no-launch-profile` (and set `ASPNETCORE_URLS`).

---

## Audit Fields & Soft Delete

`BaseAuditableEntity`'s `CreatedAt`/`CreatedBy`/`UpdatedAt`/`UpdatedBy`/`IsDeleted` all have private setters and are populated by `AuditableEntityInterceptor` (`Infrastructure/Persistence/Interceptors/AuditableEntityInterceptor.cs`), a `SaveChangesInterceptor` registered in `AddInfrastructure`. **Never set these fields manually** — there's no public API to do so, and doing it via the change tracker directly would just get overwritten on the next save.

- On `Added`, the interceptor stamps `CreatedAt`/`CreatedBy`.
- On `Modified`, it stamps `UpdatedAt`/`UpdatedBy`.
- **`Remove()` performs a soft delete, not a real one.** The interceptor intercepts entities in the `Deleted` state, flips them back to `Unchanged` (not `Modified` — that would mark every column as changed and overwrite the rest of the row; `Unchanged` plus explicit property writes keeps the resulting `UPDATE` scoped to just `IsDeleted`/`UpdatedAt`/`UpdatedBy`), and sets `IsDeleted = true` plus `UpdatedAt`/`UpdatedBy`. No row is ever physically removed through `SaveChanges`.
- On a soft-deleted row, `UpdatedAt`/`UpdatedBy` record who deleted it and when — there's no separate `DeletedAt`/`DeletedBy`. Any later update or restore overwrites that information.
- `CreatedBy`/`UpdatedBy` are populated from `ICurrentUser.UserName` (falls back to `"system"` when there's no authenticated user); `ICurrentUser` never throws.
- Soft-deleted rows are excluded from normal queries by the named `"SoftDelete"` query filter (`!IsDeleted`, see Multi-Tenancy above). To read deleted rows, use `IgnoreQueryFilters(["SoftDelete"])`.
- **`DbSet.ExecuteDelete()`/`ExecuteUpdate()` bypass `SaveChanges` entirely** — they compile straight to SQL and never run through the interceptor. Don't use them on audited/soft-deletable entities; anything needing audit stamping or soft delete must go through `SaveChanges`/`SaveChangesAsync`.
- `CreatedBy`/`UpdatedBy` are `nvarchar(100)` (DB v2), configured once in `TheraHubDbContext.OnModelCreating` via a loop over all root entity types deriving from `BaseAuditableEntity` — not per-entity, so new entities get it automatically.

---

## Entities (DB-first mapping)

Entities are hand-written and mapped to the existing DB v2 tables with an `IEntityTypeConfiguration<T>`. Never commit scaffolded code.

- **Domain:** `Id` (int) + `PublicId` (Guid), private setters, no navigation properties, a constructor for the required data. Never `Guid.NewGuid()` for `PublicId`.
- **Table and keys:** `ToTable("<Table>", "<Schema>")` (schemas: `Prac`, `Sec`, `Clin`, `Cnfg`); `Id` → `HasColumnName("<Table>Id")`; FK columns keep the PK name (`PracticeId`, `AppUserId`).
- **`PublicId`:** `ValueGeneratedOnAdd().HasDefaultValueSql("NEWSEQUENTIALID()")` so the database generates it (without the default SQL, EF would generate the Guid in the client).
- **Lengths and nullability** exactly as in the DB. `varchar` columns also get `IsUnicode(false)`.
- **Column defaults:** do not use `HasDefaultValue` for value types (`bool`, `short`, `byte`). EF treats the CLR default (`false`, `0`) as "not set" and sends the database default instead. Set the same default in the entity (property initializer or constructor) so EF always sends an explicit value.
- **Triggers:** a table with a trigger needs `builder.ToTable("<Table>", "<Schema>", t => t.HasTrigger("TR_..."))`, or EF uses a plain `OUTPUT` clause that SQL Server rejects. Tables with triggers in DB v2:
  - `Clin.ClientSystem` — `TR_ClientSystem_ValidateCurrentPsychologist`
  - `Clin.ClinicalNote` — `TR_ClinicalNote_PreventChangeAfterClose`
  - `Clin.ClinicalNoteAddendum` — `TR_ClinicalNoteAddendum_PreventChangeAfterClose`
  - `Clin.ClinicalRecord` — `TR_ClinicalRecord_PreventMigratedChange`
  - `Clin.ClinicalRecordAddendum` — `TR_ClinicalRecordAddendum_PreventChangeAfterClose`
  - `Clin.IndividualIntake` — `TR_IndividualIntake_PreventChangeAfterClose`
  - `Clin.SystemicIntake` — `TR_SystemicIntake_PreventChangeAfterClose`
- `Practice`, `AppUser` and `Psychologist` have no triggers.

---

## Stack

| Concern | Technology |
|---|---|
| Backend framework | ASP.NET Core 10 |
| ORM | EF Core 10, DB-first (SQL Server only; Dapper allowed for read-only reports) |
| Database (local) | SQL Server Developer |
| Database (production pilot) | SQL Server Express |
| Validation | FluentValidation |
| Frontend | Angular 22 |
| API testing | Postman |
| IDE | Visual Studio + VS Code |

---

## Custom Mediator / CQRS Pattern

The project implements its **own CQRS mediator** (not MediatR). Understanding this pattern is essential for adding new features.

**Abstractions** (defined in `TheraHub.Application/Abstractions/Mediator/`):
- `ICommand<TResult>` / `IQuery<TResult>` — marker interfaces for requests
- `ICommandHandler<TCommand, TResult>` / `IQueryHandler<TQuery, TResult>` — handler contracts; they return `Task<Result<TResult>>`
- `ISender` — dispatches commands and queries through the pipeline via `SendCommandAsync<TResult>(command, ct)` and `SendQueryAsync<TResult>(query, ct)` (there is no single `Send()` method — commands and queries go through separate entry points)
- `IPipelineBehavior<TRequest, TResult>` — middleware interface for cross-cutting concerns

**Results and errors** (`TheraHub.Application/Abstractions/Results/`):
- `Result<T>` — `.IsSuccess`, `.Value`, `.Error` (an `Error?`, not a string; no `.IsFailure` — check `!result.IsSuccess`). An `Error` converts implicitly to `Result<T>`, so a handler can `return Error.NotFound(...)`.
- `Error(Code, Message, Type, Fields?)` with `ErrorType` `Validation | NotFound | Conflict | Forbidden` and factories `Error.NotFound/Conflict/Forbidden(code, message)` and `Error.Validation(fields)`.
- `Unit` — `TResult` for commands that return nothing (`ICommand<Unit>`, `Unit.Value`).
- `IApplicationDbContext` (`Abstractions/Persistence/`) — what handlers use for data access: `Practices`, `AppUsers`, `Psychologists` and `SaveAsync(ct)`. Handlers never use `TheraHubDbContext`. `SaveAsync` turns known database failures into an `Error` (trigger rules 50001–50010 → `Conflict`, unique indexes → `Validation` on a field or `db.duplicate`, constraints → `db.constraint`); anything else is rethrown.
- In the Api, `ToActionResult` / `ToCreatedResult` / `ToNoContentResult` (`Api/Extensions/ResultExtensions.cs`) map a `Result<T>` to 200 / 201 / 204, or to `ProblemDetails` (Validation 400 with `errors`, NotFound 404, Conflict 409, Forbidden 403) with the `Error.Code` in a `code` extension. `GlobalExceptionHandler` turns unexpected exceptions into a generic 500.

**Adding a new use case:**
1. Create a record implementing `ICommand<T>` or `IQuery<T>` in `Application` (use `ICommand<Unit>` when there is no value)
2. Add a `IValidator<YourCommand>` (FluentValidation) if validation is needed. Validation messages are in Spanish (`es` culture is set at startup; use `WithMessage` for field-specific text)
3. Implement `ICommandHandler<YourCommand, T>` or `IQueryHandler<...>`, injecting `IApplicationDbContext`
4. Handlers and validators auto-register via reflection scanning in each layer's `DependencyInjection.cs` (`AddApplication` scans for `ICommandHandler<,>`/`IQueryHandler<,>` implementations and validators) — no manual registration needed
5. Inject `ISender` into a controller, call `sender.SendCommandAsync(command, cancellationToken)` or `sender.SendQueryAsync(...)`, and return `this.ToActionResult(result)` (or `ToNoContentResult` / `ToCreatedResult`)

**Pipeline execution order:**
`ISender.SendCommandAsync()`/`SendQueryAsync()` → `ValidationBehavior` (FluentValidation, async; failures grouped by camelCase property path into `Error.Validation`) → handler → `Result<T>`

**Working examples:** `GET /api/me` (`Application/Me/`, `Api/Controllers/MeController.cs`) and `PUT /api/practice/name` (`Application/Practices/RenamePracticeCommand*.cs`, `Api/Controllers/PracticeController.cs`). Both requests are in `TheraHub.Api.http`.

> ⚠️ C# does not infer generic type arguments from return types. Always specify `<TResult>` explicitly when calling `ExecutePipelineAsync<TResult>(...)`.

---

## Key Conventions

- **Target Framework**: .NET 10, set in `Directory.Build.props` (together with Nullable and ImplicitUsings, enabled globally)
- **SDK** is pinned in `global.json`
- **Package versions** live only in `Directory.Packages.props` (Central Package Management) — never put `Version` in a `.csproj`
- All handlers are async; return `Task<Result<T>>` rather than throwing exceptions
- `Result<T>` is the standard return type for all handler responses — do not throw for expected failures
- FluentValidation validators live alongside their command/query in the `Application` layer
- Never use Singleton services that depend on Scoped services (captive dependency anti-pattern)

---

## MVP Modules

| # | Module | Status |
|---|---|---|
| 1 | Auth & Users | 🔄 In progress |
| 2 | Patients & Client Systems | 📋 Pending |
| 3 | Scheduling | 📋 Pending |
| 4 | Clinical Records | 📋 Pending |
| 5 | Billing & Payments | 📋 Pending |
| 6 | Reports & Dashboard | 📋 Pending |
| 7 | Settings | 📋 Pending |

> **Out of MVP scope:** Platform billing module (subscription charged to psychologists for using TheraHub).

---

## GitHub Issues — Backend Execution Order

| Issue | Description | Status |
|---|---|---|
| #14 | Create .NET solution and project structure | ✅ Done |
| #15 | Implement custom mediator pattern | ✅ Done |
| #18 | Define core domain entities and base abstractions | ✅ Done |
| #19 | Configure EF Core with multi-tenant global query filters | ✅ Done |
| #31 | Populate audit fields and soft delete via SaveChanges interceptor | ✅ Done |
| #33 | Upgrade backend to .NET 10 LTS | ✅ Done |
| #34 | Align backend foundation with DB v2 (results/errors, entities, multi-tenancy) | ✅ Done |
| #21 | Implement Auth: registration + login + JWT (block G, after the MVP demo) | 📋 Pending |

---

## Git Workflow
 
- **Never commit directly to `main`** — it is a protected branch.
- **Always create a feature branch first:**
```bash
  git checkout -b feature/<issue-number>-<short-description>
  # or
  git checkout -b fix/<short-description>
  git checkout -b docs/<short-description>
```
- **Commit on the feature branch**, then push:
```bash
  git push origin <branch-name>
```
- **Never open PRs or push to main directly** — remind the user to open the PR manually on GitHub.
- **Always include `Closes #N`** in commit messages or PR body to auto-close the linked Issue.
- **Prefer small, frequent commits** with descriptive messages using conventional commits format:
  - `feat:`, `fix:`, `docs:`, `refactor:`, `test:`, `chore:`

---

## What NOT to do

- ❌ Do not use MediatR — the custom mediator is intentional
- ❌ Do not create EF migrations or run `dotnet ef database update` — the schema is DB-first and managed outside this repo
- ❌ Do not print, log or commit connection strings or passwords
- ❌ Do not omit `PracticeId` / `ITenantEntity` from any new tenant-scoped entity (that is what attaches the `"Tenant"` filter), and do not add an unnamed `HasQueryFilter` to a configuration
- ❌ Do not use `TheraHubDbContext` in handlers — use `IApplicationDbContext`
- ❌ Do not expose data across tenants in any query
- ❌ Do not throw exceptions for expected business failures — use `Result<T>`
- ❌ Do not register handlers or validators manually — they auto-register via reflection