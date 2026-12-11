using CampaignTracker.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.MsSql;
using Xunit;

namespace CampaignTracker.Api.IntegrationTests;

/// <summary>
/// Runs the real API against a real SQL Server in Docker (not SQLite or the in-memory provider),
/// so the SQL that EF Core generates is the SQL that runs in Azure SQL.
/// </summary>
public sealed class SqlServerApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _sql = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    public SqlCommandRecorder SqlRecorder { get; } = new();

    public async Task InitializeAsync()
    {
        await _sql.StartAsync();

        // Same migration that ships with the app, including the seeded demo campaign.
        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<CampaignDbContext>().Database.MigrateAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // "Testing" (not Development) so Program.cs doesn't migrate on startup; InitializeAsync does it.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:CampaignDb", _sql.GetConnectionString());

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<CampaignDbContext>>();
            services.AddDbContext<CampaignDbContext>(options => options
                .UseSqlServer(_sql.GetConnectionString())
                .AddInterceptors(SqlRecorder));
        });
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _sql.DisposeAsync();
    }
}
