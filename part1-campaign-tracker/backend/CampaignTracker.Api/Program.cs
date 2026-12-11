using CampaignTracker.Api.Data;
using CampaignTracker.Api.Endpoints;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Locally this comes from user-secrets or appsettings.Development.json. In Azure, the Bicep
// template sets the App Service setting "ConnectionStrings__CampaignDb", which overrides it.
var connectionString = builder.Configuration.GetConnectionString("CampaignDb")
    ?? throw new InvalidOperationException("Connection string 'CampaignDb' is not configured.");

builder.Services.AddDbContext<CampaignDbContext>(options =>
    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

builder.Services.AddProblemDetails();

// Reject oversized bodies early. A campaign payload is a few hundred bytes.
builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 16 * 1024);

var app = builder.Build();

app.UseExceptionHandler();   // unhandled errors become RFC 7807 ProblemDetails with no stack traces
app.UseStatusCodePages();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}
// No UseHttpsRedirection: App Service terminates TLS and enforces HTTPS itself (httpsOnly in Bicep),
// and the container in docker-compose only listens on HTTP.

// Security headers. API responses are JSON only, so nothing may run there. The Angular SPA
// (served from wwwroot in the same origin) gets a policy that allows only its own scripts and styles.
const string ApiCsp = "default-src 'none'; frame-ancestors 'none'";
const string SpaCsp = "default-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; " +
                      "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["Referrer-Policy"] = "no-referrer";
    headers["Content-Security-Policy"] = context.Request.Path.StartsWithSegments("/api") ? ApiCsp : SpaCsp;
    await next();
});

// Angular build output (copied into wwwroot by the Dockerfile and the deploy pipeline).
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapCampaignEndpoints();
app.MapGet("/health", () => TypedResults.Ok("Healthy")).ExcludeFromDescription();

// Any other path is an Angular client-side route, so it gets index.html. Unknown /api paths get
// a 404 instead; otherwise a typo in an API URL would return the SPA's HTML with a 200.
app.MapGroup("/api").MapFallback(() => TypedResults.NotFound());
app.MapFallbackToFile("index.html");

// Applying migrations at startup is for local development only. In pipelines, migrations are
// applied as a separate, auditable step (an idempotent SQL script or migration bundle).
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<CampaignDbContext>().Database.Migrate();
}

app.Run();

// No 'public partial class Program' needed: since .NET 10 the generated Program class is public,
// which is what WebApplicationFactory<Program> in the integration tests relies on.
