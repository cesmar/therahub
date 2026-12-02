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
- **`ICurrentTenant`** (`TheraHub.Application/Abstractions/Tenancy/ICurrentTenant.cs`) exposes `PracticeId`. It's implemented by `Infrastructure/Services/CurrentTenant.cs`, which reads the `practiceId` claim off the current `HttpContext.User` — it throws if there's no authenticated user, so it can't be resolved outside a request (e.g. in background jobs) without a different implementation.
- **Global query filters are applied per-entity, not automatically.** `TheraHubDbContext.OnModelCreating` calls `ApplyConfigurationsFromAssembly` for conventional config, then explicitly applies each tenant-scoped `IEntityTypeConfiguration<T>` (see `UserConfiguration`, `PsychologistConfiguration`). Each of those configs calls `builder.HasQueryFilter(e => e.PracticeId == _dbContext.CurrentPracticeId && !e.IsDeleted)` in `Configure()`. **When adding a new tenant-scoped entity, you must wire this up by hand**: give the configuration class a constructor taking `TheraHubDbContext`, add the query filter, and add the `new XConfiguration(this)` line in `OnModelCreating`. There is no base-class or reflection mechanism doing this for you.
- **Tenant-scoped configuration classes must depend on `TheraHubDbContext`, not `ICurrentTenant`, in their query filters.** `TheraHubDbContext` exposes `public int CurrentPracticeId => _currentTenant.PracticeId;` specifically for this. EF Core caches the built model across requests, so a filter closure that captures an injected `ICurrentTenant` instance directly gets permanently bound to whichever DbContext instance happened to build the model first (a real bug we hit and fixed). Filters rooted at a member access on the DbContext type itself are rebound by EF Core to the actual current instance at query time — that's why the property must live on the DbContext, and configuration classes must hold a reference to the DbContext (passed as `this` from `OnModelCreating`) rather than to `ICurrentTenant` or any other captured service.
- **Never expose cross-tenant data** — all queries must be scoped by PracticeId (either via the query filter above or explicitly for non-tenant-scoped lookups).

---

## Audit Fields & Soft Delete

`BaseAuditableEntity`'s `CreatedAt`/`CreatedBy`/`UpdatedAt`/`UpdatedBy`/`IsDeleted` all have private setters and are populated by `AuditableEntityInterceptor` (`Infrastructure/Persistence/Interceptors/AuditableEntityInterceptor.cs`), a `SaveChangesInterceptor` registered in `AddInfrastructure`. **Never set these fields manually** — there's no public API to do so, and doing it via the change tracker directly would just get overwritten on the next save.

- On `Added`, the interceptor stamps `CreatedAt`/`CreatedBy`.
- On `Modified`, it stamps `UpdatedAt`/`UpdatedBy`.
- **`Remove()` performs a soft delete, not a real one.** The interceptor intercepts entities in the `Deleted` state, flips them back to `Unchanged` (not `Modified` — that would mark every column as changed and overwrite the rest of the row; `Unchanged` plus explicit property writes keeps the resulting `UPDATE` scoped to just `IsDeleted`/`UpdatedAt`/`UpdatedBy`), and sets `IsDeleted = true` plus `UpdatedAt`/`UpdatedBy`. No row is ever physically removed through `SaveChanges`.
- On a soft-deleted row, `UpdatedAt`/`UpdatedBy` record who deleted it and when — there's no separate `DeletedAt`/`DeletedBy`. Any later update or restore overwrites that information.
- `CreatedBy`/`UpdatedBy` are populated from `ICurrentUser.Id` (falls back to `"system"` when there's no authenticated user); `ICurrentUser` never throws, unlike `ICurrentTenant`.
- Soft-deleted rows are excluded from normal queries by the same tenant query filter (`!e.IsDeleted`, see Multi-Tenancy above). To read deleted rows, use `IgnoreQueryFilters()`.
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
- `ICommandHandler<TCommand, TResult>` / `IQueryHandler<TQuery, TResult>` — handler contracts
- `ISender` — dispatches commands and queries through the pipeline via `SendCommandAsync<TResult>(command, ct)` and `SendQueryAsync<TResult>(query, ct)` (there is no single `Send()` method — commands and queries go through separate entry points)
- `IPipelineBehavior<TRequest, TResult>` — middleware interface for cross-cutting concerns
- `Result<T>` — return type with `.IsSuccess`, `.Value`, `.Error` (no `.IsFailure` property — check `!result.IsSuccess`)

**Adding a new use case:**
1. Create a record implementing `ICommand<Result<T>>` or `IQuery<Result<T>>` in `Application`
2. Add a `IValidator<YourCommand>` (FluentValidation) if validation is needed
3. Implement `ICommandHandler<YourCommand, Result<T>>` or `IQueryHandler<...>`
4. Handlers and validators auto-register via reflection scanning in each layer's `DependencyInjection.cs` (`AddApplication` scans for `ICommandHandler<,>`/`IQueryHandler<,>` implementations and validators) — no manual registration needed
5. Inject `ISender` into a controller and call `sender.SendCommandAsync(command, cancellationToken)` or `sender.SendQueryAsync(...)`

**Pipeline execution order:**
`ISender.SendCommandAsync()`/`SendQueryAsync()` → `ValidationBehavior` (FluentValidation) → handler → `Result<T>`

There is no sample use case in the repo. The first real examples arrive with #34 (`GET /api/me`, `RenamePractice`).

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
| #34 | Align backend foundation with DB v2 (results/errors, entities, multi-tenancy) | 🔄 In progress |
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
- ❌ Do not omit PracticeId from any new tenant-scoped entity, or forget to wire its `HasQueryFilter` in `TheraHubDbContext.OnModelCreating` (it is not automatic)
- ❌ Do not expose data across tenants in any query
- ❌ Do not throw exceptions for expected business failures — use `Result<T>`
- ❌ Do not register handlers or validators manually — they auto-register via reflection