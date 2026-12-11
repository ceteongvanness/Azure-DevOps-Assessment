# Technical Assessment: MS Azure DevOps Specialist

A take-home submission covering .NET 8, EF Core, Angular, Azure Bicep, secure input handling and an AI-assisted code review.

## Where to find each part

| Assessment item | Location |
|---|---|
| **Part 1: Backend** (`GET /api/campaigns/{id}`, `POST /api/campaigns`) | [`part1-campaign-tracker/backend/CampaignTracker.Api/Endpoints/CampaignEndpoints.cs`](part1-campaign-tracker/backend/CampaignTracker.Api/Endpoints/CampaignEndpoints.cs) |
| Part 1: DbContext and 1-to-many configuration | [`.../Data/CampaignDbContext.cs`](part1-campaign-tracker/backend/CampaignTracker.Api/Data/CampaignDbContext.cs) |
| Part 1: EF Core migration | [`.../Migrations/20261211000000_InitialCreate.cs`](part1-campaign-tracker/backend/CampaignTracker.Api/Migrations/20261211000000_InitialCreate.cs) |
| Part 1: Equivalent SQL `CREATE TABLE` script | [`part1-campaign-tracker/database/schema.sql`](part1-campaign-tracker/database/schema.sql) |
| Part 1: Angular form, detail view, routing and service | [`part1-campaign-tracker/frontend/campaign-tracker-web/src/app/`](part1-campaign-tracker/frontend/campaign-tracker-web/src/app/) |
| Part 1: Bicep (App Service Plan, App Service, connection string setting) | [`part1-campaign-tracker/infra/main.bicep`](part1-campaign-tracker/infra/main.bicep) |
| Part 1: Security (validation and sanitisation, with explanation) | [`part1-campaign-tracker/SECURITY.md`](part1-campaign-tracker/SECURITY.md) and [`.../Validation/CreateCampaignValidator.cs`](part1-campaign-tracker/backend/CampaignTracker.Api/Validation/CreateCampaignValidator.cs) |
| **Part 2: AI code review** (issues, rewrite, prompt, raw output, 3-bullet diff) | [`part2-ai-code-review/README.md`](part2-ai-code-review/README.md) |
| **Part 3: AI context file** (optional) | [`CLAUDE.md`](CLAUDE.md) |
| CI pipeline (bonus) | [`azure-pipelines.yml`](azure-pipelines.yml) |

## Repository structure

```
.
├── README.md                      ← you are here
├── CLAUDE.md                      ← Part 3: guardrails for AI agents
├── azure-pipelines.yml            ← CI: build + test API and SPA, lint Bicep
├── part1-campaign-tracker/
│   ├── SECURITY.md                ← security approach for the POST endpoint
│   ├── backend/
│   │   ├── CampaignTracker.sln
│   │   ├── CampaignTracker.Api/
│   │   │   ├── Domain/            ← Campaign, Event (entities)
│   │   │   ├── Contracts/         ← request/response DTOs (records)
│   │   │   ├── Data/              ← DbContext, UTC converter
│   │   │   ├── Migrations/        ← EF Core InitialCreate
│   │   │   ├── Validation/        ← CreateCampaignValidator
│   │   │   ├── Endpoints/         ← Minimal API route group
│   │   │   ├── Program.cs
│   │   │   └── CampaignTracker.Api.http   ← runnable request samples
│   │   └── CampaignTracker.Api.Tests/     ← xUnit tests for validation rules
│   ├── database/schema.sql        ← idempotent SQL equivalent of the migration
│   ├── frontend/campaign-tracker-web/     ← Angular app
│   │   └── src/app/campaigns/     ← model, service, campaign-form, campaign-detail
│   └── infra/                     ← main.bicep + main.dev.bicepparam
└── part2-ai-code-review/          ← prompt, raw AI output, final code, write-up
```

### Why it's organised this way

- **One top-level folder per assessment part.** A reviewer can go straight to what they are grading, and Part 2 (a write-up) doesn't get mixed into a runnable app.
- **Part 1 is split by deployable unit: `backend/`, `frontend/`, `infra/`, `database/`.** Each one has its own toolchain and its own CI job, and would have its own release cadence. This matches how the pipeline builds them.
- **The backend is one project with feature folders, not Clean Architecture layers.** For two endpoints, separate Domain, Application and Infrastructure projects would be mostly boilerplate. The folders still keep entities, contracts, validation and data access apart, so the code can be split into projects later without changing logic.
- **Root-level `CLAUDE.md` and pipeline.** AI agents and CI tools look for these files at the repo root.

## Running locally

**Prerequisites:** .NET 8 SDK, Node 22+, SQL Server LocalDB (or Docker `mcr.microsoft.com/mssql/server`, with the connection string in `appsettings.Development.json` changed to match).

```bash
# API: applies the migration and seeds a demo campaign on startup in Development
cd part1-campaign-tracker/backend
dotnet test
dotnet run --project CampaignTracker.Api          # http://localhost:5080

# Angular: dev server proxies /api to http://localhost:5080
cd part1-campaign-tracker/frontend/campaign-tracker-web
npm install
npm start                                          # http://localhost:4200
```

Open http://localhost:4200. Choose **Demo campaign** to see campaign #1 with its 3 seeded events, or create a new campaign. After it's created, the app goes to that campaign's detail page.

**Deploying the infrastructure:**

```bash
az deployment group create -g <resource-group> \
  --template-file part1-campaign-tracker/infra/main.bicep \
  --parameters part1-campaign-tracker/infra/main.dev.bicepparam
```

## Key design decisions

- **Avoiding N+1:** `GET /api/campaigns/{id}` projects the campaign and its events into a DTO in one LINQ query. EF Core turns this into a single `LEFT JOIN`. It also uses `AsNoTracking` and returns no entities. An index on `Events(CampaignId, Timestamp)` serves both the filter and the sort.
- **Validation is in three places:** the Angular form (for user experience), the API validator (the authority, returning RFC 7807 `ValidationProblem`), and the database (`CHECK (EndDate > StartDate)`, `NOT NULL`, length limits).
- **Dates are UTC end to end.** The Angular app sends ISO-8601 UTC, the API normalises to UTC, and a value converter tags values read from `datetime2` as UTC.
- **No secrets anywhere.** The App Service connects to Azure SQL with its system-assigned managed identity. The connection string app setting contains no password.
- **Migrations at startup run in Development only.** In real environments they would be a separate, auditable pipeline step, using an idempotent script or a migration bundle.

## Assumptions and trade-offs

- `POST` creates the campaign only. Events are assumed to be recorded by a separate ingestion path, and are seeded for the demo.
- Authentication and authorisation are out of scope. In production I would add Entra ID (`Microsoft.Identity.Web`) and an authorisation policy on the route group.
- The Bicep covers what the brief asks for (plan, app and setting). The Azure SQL server, Key Vault and Application Insights would be separate modules.
