# Security approach — POST /api/campaigns

The goal is to stop SQL injection and XSS with several independent layers, so the system stays safe if any one layer is removed.

## 1. SQL injection: parameterised data access only

- All database access goes through EF Core LINQ. EF Core sends values as SQL parameters (`@p0`, `@p1`, …), never by concatenating them into SQL. A name such as `x'; DROP TABLE Campaigns;--` would be stored as plain text.
- The code never calls `FromSqlRaw` or `ExecuteSqlRaw` with string concatenation. This is a project rule in [`CLAUDE.md`](../CLAUDE.md), so AI agents follow it too.
- In Azure, the app connects with a managed identity that has only `db_datareader` and `db_datawriter`, with no DDL rights (see [`database/grant-app-identity.sql`](database/grant-app-identity.sql)). Even a successful injection could not drop tables. Schema changes run from the pipeline under a separate admin identity.
- Integration tests send the injection payloads to the real endpoint, backed by a real SQL Server, and check that they're rejected.

## 2. Input validation: allowlist, reject rather than rewrite

See [`CreateCampaignValidator.cs`](backend/CampaignTracker.Api/Validation/CreateCampaignValidator.cs).

| Rule | Why |
|---|---|
| Request DTO (`CreateCampaignRequest`) separate from the entity | Prevents over-posting: clients cannot set `Id` or attach `Events`. |
| `Name` is required, trimmed, NFC-normalised and at most 200 characters (also a DB column limit) | Ensures integrity and stops look-alike Unicode duplicates. |
| `Name` must match an allowlist: letters (any language), digits, spaces and `. , ' & ( ) - _ : ! ? # / +` | Angle brackets, double quotes, backticks, semicolons, `=`, braces, backslashes and control characters can't get in, so stored values can't carry markup or script. |
| `Name` must not start with `+ - @ =` | Prevents CSV/formula injection when campaigns are exported to Excel. |
| Dates are required and between 2000 and 2100; `EndDate > StartDate`; values are normalised to UTC | Ensures business rules and integrity. The DB check constraint `CK_Campaigns_EndAfterStart` enforces the date rule again. |
| Request body limited to 16 KB (Kestrel) | Rejects payload-flooding requests cheaply. |
| Regex has a 100 ms timeout and is source-generated | Protects against ReDoS. |

**Why reject instead of sanitise?** Stripping or HTML-encoding input on the way in changes the data silently: `Tom & Jerry` would be stored as `Tom &amp; Jerry`, and different outputs (HTML, CSV, JSON) need different encodings anyway. The approach here is to *validate on input* (reject what isn't allowed, with a clear 400 `ValidationProblem`) and *encode on output* (see below). If the business later needs free-text fields that allow markup, the right tool is an HTML sanitiser such as `Ganss.Xss.HtmlSanitizer` on that field only.

## 3. XSS: output encoding and headers

- **Angular** escapes everything bound with `{{ }}` interpolation, and the app never uses `[innerHTML]` or `bypassSecurityTrust*`. Server error messages are shown as text too.
- **API responses** are JSON only, with `X-Content-Type-Options: nosniff` and `Content-Security-Policy: default-src 'none'; frame-ancestors 'none'`. A browser won't interpret a response as HTML, and nothing can run or be framed in the API's origin.
- **Errors** go through `UseExceptionHandler` and ProblemDetails, so stack traces and SQL details are never returned to clients.

## 4. Transport and configuration

- `httpsOnly`, TLS 1.2 minimum, FTPS disabled and HSTS outside Development (see [`infra/modules/appservice.bicep`](infra/modules/appservice.bicep)).
- Azure SQL accepts **Entra authentication only**, with SQL logins disabled. The app uses its managed identity, so there is no password in configuration, source control or pipeline variables.
- The pipeline signs in to Azure with OIDC federation, and the Application Insights connection string is a Key Vault reference.
- The Angular SPA is served from the same origin with its own CSP (`default-src 'self'`, no inline scripts). The API keeps `default-src 'none'`.
