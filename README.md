# Technical Assessment: MS Azure DevOps Specialist

A take-home submission covering .NET 10, EF Core, Angular, Azure Bicep, secure input handling, CI/CD and an AI-assisted code review.

## Where to find each part

| Assessment item | Location |
|---|---|
| **Part 1: Backend** (`GET /api/campaigns/{id}`, `POST /api/campaigns`) | [`part1-campaign-tracker/backend/CampaignTracker.Api/Endpoints/CampaignEndpoints.cs`](part1-campaign-tracker/backend/CampaignTracker.Api/Endpoints/CampaignEndpoints.cs) |
| Part 1: Proof there is no N+1 (asserts exactly one SQL query against real SQL Server) | [`.../CampaignTracker.Api.IntegrationTests/CampaignEndpointsTests.cs`](part1-campaign-tracker/backend/CampaignTracker.Api.IntegrationTests/CampaignEndpointsTests.cs) |
| Part 1: DbContext and 1-to-many configuration | [`.../Data/CampaignDbContext.cs`](part1-campaign-tracker/backend/CampaignTracker.Api/Data/CampaignDbContext.cs) |
| Part 1: EF Core migration | [`.../CampaignTracker.Api/Migrations/`](part1-campaign-tracker/backend/CampaignTracker.Api/Migrations/) |
| Part 1: Equivalent SQL `CREATE TABLE` script | [`part1-campaign-tracker/database/schema.sql`](part1-campaign-tracker/database/schema.sql) |
| Part 1: Angular form, detail view, routing and service | [`part1-campaign-tracker/frontend/campaign-tracker-web/src/app/`](part1-campaign-tracker/frontend/campaign-tracker-web/src/app/) |
| Part 1: Bicep (App Service Plan, App Service, connection string setting) | [`part1-campaign-tracker/infra/modules/appservice.bicep`](part1-campaign-tracker/infra/modules/appservice.bicep), composed by [`infra/main.bicep`](part1-campaign-tracker/infra/main.bicep) |
| Part 1: Security (validation and sanitisation, with explanation) | [`part1-campaign-tracker/SECURITY.md`](part1-campaign-tracker/SECURITY.md) and [`.../Validation/CreateCampaignValidator.cs`](part1-campaign-tracker/backend/CampaignTracker.Api/Validation/CreateCampaignValidator.cs) |
| **Part 2: AI code review** (issues, rewrite, prompt, raw output, 3-bullet diff) | [`part2-ai-code-review/README.md`](part2-ai-code-review/README.md) |
| **Part 3: AI context file** (optional) | [`CLAUDE.md`](CLAUDE.md) |
| Extra: CI/CD (GitHub Actions, OIDC, staging slot + swap) | [`.github/workflows/`](.github/workflows/) and [`docs/deployment.md`](docs/deployment.md) |
| Extra: Local stack in one command | [`part1-campaign-tracker/docker-compose.yml`](part1-campaign-tracker/docker-compose.yml) |

## Repository structure

```
.
├── README.md                      ← you are here
├── CLAUDE.md                      ← Part 3: guardrails for AI agents
├── .github/workflows/
│   ├── ci.yml                     ← PRs: unit + integration tests, Angular, Bicep lint
│   └── deploy.yml                 ← main: OIDC login → infra → migrations → staging → swap
├── azure-pipelines.yml            ← same CI for Azure DevOps Pipelines
├── docs/deployment.md             ← one-time Azure/GitHub setup for the deploy pipeline
├── part1-campaign-tracker/
│   ├── SECURITY.md                ← security approach for the POST endpoint
│   ├── Dockerfile                 ← API + Angular in one image (same layout as the App Service zip)
│   ├── docker-compose.yml         ← SQL Server + app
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
│   │   │   └── CampaignTracker.Api.http          ← runnable request samples
│   │   ├── CampaignTracker.Api.Tests/            ← xUnit unit tests (validation rules)
│   │   └── CampaignTracker.Api.IntegrationTests/ ← Testcontainers SQL Server + WebApplicationFactory
│   ├── database/
│   │   ├── schema.sql             ← idempotent SQL equivalent of the migration
│   │   └── grant-app-identity.sql ← least-privilege DB users for the app's managed identities
│   ├── frontend/campaign-tracker-web/            ← Angular app
│   │   └── src/app/campaigns/     ← model, service, campaign-form, campaign-detail
│   └── infra/
│       ├── main.bicep             ← composes the modules below
│       ├── main.dev.bicepparam
│       └── modules/               ← appservice (+ staging slot), sql, keyvault, keyvault-access, monitoring
└── part2-ai-code-review/          ← prompt, raw AI output, final code, write-up
```

### Why it's organised this way

- **One top-level folder per assessment part.** A reviewer can go straight to what they are grading, and Part 2 (a write-up) doesn't get mixed into a runnable app.
- **Part 1 is split by concern: `backend/`, `frontend/`, `infra/`, `database/`.** Each has its own toolchain and its own CI job. They come together at packaging time: the Angular build goes into the API's `wwwroot`, so one artifact is deployed to one App Service, the SPA and API share an origin, and no CORS is needed.
- **The backend is one project with feature folders, not Clean Architecture layers.** For two endpoints, separate Domain, Application and Infrastructure projects would be mostly boilerplate. The folders still keep entities, contracts, validation and data access apart.
- **Unit and integration tests are separate projects.** Unit tests run anywhere in milliseconds. Integration tests need Docker, and CI shows them as a separate step.
- **Bicep is split into modules by resource concern.** The brief's App Service requirement is in `appservice.bicep`, and `main.bicep` only wires the modules together.

## Running locally

### Option A: Docker (one command)

```bash
cd part1-campaign-tracker
docker compose up --build        # then open http://localhost:8080
```

This starts SQL Server and the app. On startup the app applies the migration and seeds a demo campaign. Choose **Demo campaign** to see campaign #1 with its 3 events.

### Option B: .NET + Angular dev servers

**Prerequisites:** .NET 10 SDK, Node 22+, and SQL Server (LocalDB, or the `sql` service from compose with the connection string in `appsettings.Development.json` changed to match).

```bash
cd part1-campaign-tracker/backend
dotnet test                                        # unit + integration (integration needs Docker)
dotnet run --project CampaignTracker.Api          # http://localhost:5080

cd part1-campaign-tracker/frontend/campaign-tracker-web
npm install && npm start                           # http://localhost:4200, proxies /api to :5080
```

## CI/CD

- **[`ci.yml`](.github/workflows/ci.yml)** runs on every pull request. It builds the solution and runs the unit tests, then the integration tests against a real SQL Server container. It also runs the Angular tests and production build, and builds and lints the Bicep.
- **[`deploy.yml`](.github/workflows/deploy.yml)** runs on every push to `main`:
  1. Reruns CI.
  2. Packages the app and an EF Core migration bundle.
  3. Signs in to Azure with **OIDC** (no stored secrets).
  4. Runs `what-if`, then deploys the Bicep.
  5. Applies migrations and grants the app's managed identities least-privilege database access.
  6. Deploys to the **staging slot**, smoke-tests it, then **swaps** it into production.

  If the smoke test fails, production is never touched. Setup steps are in [`docs/deployment.md`](docs/deployment.md).

## Key design decisions

- **.NET 10 (LTS).** The brief doesn't name a version. .NET 8 and .NET 9 both reached end of support on 10 November 2026, so the API, tests, Docker images, App Service runtime (`DOTNETCORE|10.0`) and pipelines all target .NET 10, which is supported until November 2028.
- **Avoiding N+1:** `GET /api/campaigns/{id}` projects the campaign and its events into a DTO in one LINQ query, which EF Core turns into a single `LEFT JOIN`. An integration test records every SQL command and asserts there is exactly one. It also uses `AsNoTracking` and returns no entities. An index on `Events(CampaignId, Timestamp)` serves both the filter and the sort.
- **Validation is in three places:** the Angular form (for user experience), the API validator (the authority, returning RFC 7807 `ValidationProblem`), and the database (`CHECK (EndDate > StartDate)`, `NOT NULL`, length limits).
- **Dates are UTC end to end.** The Angular app sends ISO-8601 UTC, the API normalises to UTC, and a value converter tags values read from `datetime2` as UTC.
- **No secrets anywhere:**
  - The app reaches Azure SQL with its managed identity, and SQL accepts Entra authentication only.
  - The Application Insights connection string is a Key Vault reference.
  - The pipeline uses OIDC.
  - The only password in the repo is the throwaway SA password for the local compose container.
- **Schema changes are a pipeline step,** run with an EF Core migration bundle. The app runs migrations on startup only in Development.
- **One origin for the SPA and API.** It serves a strict `default-src 'none'` CSP on `/api` and a self-only CSP for the SPA. Unknown `/api/*` paths return 404, so they don't fall through to `index.html`.

## Assumptions and trade-offs

- `POST` creates the campaign only. Events are assumed to be recorded by a separate ingestion path, and are seeded for the demo.
- Authentication and authorisation are out of scope. In production I would add Entra ID (`Microsoft.Identity.Web`) and an authorisation policy on the route group.
- Azure SQL allows Azure services through its firewall. Production would use a private endpoint and VNet integration, with public access disabled.
- Only a `dev` environment is wired up. `prod` would be the same job with its own GitHub environment (with required reviewers), parameter file and federated credential.
