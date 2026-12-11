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
app.UseHttpsRedirection();

// Defence-in-depth headers: the API serves only JSON, so nothing should run in its origin.
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
    headers["Referrer-Policy"] = "no-referrer";
    await next();
});

app.MapCampaignEndpoints();
app.MapGet("/health", () => TypedResults.Ok("Healthy")).ExcludeFromDescription();

// Applying migrations at startup is for local development only. In pipelines, migrations are
// applied as a separate, auditable step (an idempotent SQL script or migration bundle).
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<CampaignDbContext>().Database.Migrate();
}

app.Run();

public partial class Program; // makes the entry point visible to WebApplicationFactory integration tests
