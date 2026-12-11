# CLAUDE.md: rules for AI agents working in this repository

These rules apply to any AI coding agent (Claude Code, Copilot, Cursor) working on this repository. If a change can't satisfy a rule, stop and explain why instead of working around it.

## Project map

- `part1-campaign-tracker/backend/`: ASP.NET Core 10 Minimal API with EF Core 10 on Azure SQL (`CampaignTracker.sln`)
- `part1-campaign-tracker/frontend/campaign-tracker-web/`: Angular (standalone components, no NgModules)
- `part1-campaign-tracker/backend/CampaignTracker.Api.IntegrationTests/`: Testcontainers tests (need Docker)
- `part1-campaign-tracker/infra/`: Bicep (`main.bicep` composes `modules/`). `part1-campaign-tracker/database/`: SQL scripts.
- `.github/workflows/`: CI (PRs) and Deploy (main → staging slot → swap). See `docs/deployment.md`.
- `part2-ai-code-review/`: assessment write-up. Don't modify it unless asked.

## Rules

1. **Data access must be parameterised. No raw SQL built from strings.**
   Use EF Core LINQ. `FromSqlRaw`/`ExecuteSqlRaw` with string concatenation or interpolation is forbidden. Use `FromSql($"...")` (interpolated, parameterised) only if LINQ can't express the query. Read-only queries must use `AsNoTracking()` and **project to a DTO with `Select`**. Never return EF entities from endpoints, and never load a navigation collection in a loop (N+1).

2. **Validate every new input on the server, and keep the client in sync.**
   Every request DTO gets a validator in `backend/CampaignTracker.Api/Validation/` that *rejects* invalid input with `TypedResults.ValidationProblem`. Don't rewrite input silently. Free-text fields use an allowlist regex. Any client-side Angular validator must mirror a server rule, never replace one. In Angular, never use `[innerHTML]` or `bypassSecurityTrust*`.

3. **No secrets in code, config or Bicep.**
   Connection strings use managed identity (`Authentication=Active Directory Managed Identity`). Anything sensitive goes in Key Vault or App Service settings, injected at deploy time. Mark Bicep params `@secure()` if they could ever hold a secret. Don't commit `appsettings.*.json` files that contain credentials.

4. **Every schema change ships as a migration and a SQL script, together.**
   Change the model in `CampaignDbContext.OnModelCreating` (Fluent API, not data annotations). Then run `dotnet ef migrations add <Name>` from `backend/CampaignTracker.Api`, and update `database/schema.sql` so it stays idempotent and equivalent. Never edit a migration that has already been applied to a shared environment.

5. **Keep it buildable and tested before you finish.**
   Before declaring a task done, run `dotnet build` and `dotnet test` in `backend/`, and `npm run build` and `npm test -- --watch=false` in the Angular app. New validation rules need a unit test in `CampaignTracker.Api.Tests`. A new or changed query needs an integration test that asserts its SQL command count with `SqlCommandRecorder`, so an N+1 regression fails CI. Infrastructure changes go in a Bicep module and must pass `az bicep lint`. Never add a manual Azure Portal step. Follow existing conventions: file-scoped namespaces, `sealed record` DTOs, `TypedResults`, `CancellationToken` on every async endpoint, Angular `inject()` and signals, and `Observable`s returned from services.
