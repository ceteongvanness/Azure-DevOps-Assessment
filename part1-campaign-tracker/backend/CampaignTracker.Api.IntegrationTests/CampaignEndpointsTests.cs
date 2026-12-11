using System.Net;
using System.Net.Http.Json;
using CampaignTracker.Api.Contracts;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace CampaignTracker.Api.IntegrationTests;

public sealed class CampaignEndpointsTests(SqlServerApiFactory factory) : IClassFixture<SqlServerApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Get_returns_campaign_with_events_in_a_single_sql_query()
    {
        factory.SqlRecorder.Clear();

        var campaign = await _client.GetFromJsonAsync<CampaignDto>("/api/campaigns/1");

        Assert.NotNull(campaign);
        Assert.Equal("Spring Launch 2026", campaign.Name);
        Assert.Equal(3, campaign.Events.Count);

        // The N+1 check: one campaign with three events must cost exactly one round trip,
        // with the events brought back by a join, not by a query per event.
        var query = Assert.Single(factory.SqlRecorder.Commands);
        Assert.Contains("LEFT JOIN", query, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Get_returns_events_ordered_by_timestamp_as_utc()
    {
        var campaign = await _client.GetFromJsonAsync<CampaignDto>("/api/campaigns/1");

        Assert.Equal(campaign!.Events.OrderBy(e => e.Timestamp), campaign.Events);
        Assert.All(campaign.Events, e => Assert.Equal(DateTimeKind.Utc, e.Timestamp.Kind));
    }

    [Fact]
    public async Task Get_unknown_id_returns_404()
    {
        var response = await _client.GetAsync("/api/campaigns/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Post_valid_campaign_returns_201_and_can_be_read_back()
    {
        var request = new CreateCampaignRequest(
            "Integration Test Campaign",
            new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc));

        var response = await _client.PostAsJsonAsync("/api/campaigns", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CampaignDto>();
        Assert.Equal($"/api/campaigns/{created!.Id}", response.Headers.Location?.OriginalString);

        var fetched = await _client.GetFromJsonAsync<CampaignDto>(response.Headers.Location);
        Assert.Equal("Integration Test Campaign", fetched!.Name);
        Assert.Empty(fetched.Events);
    }

    [Theory]
    [InlineData("<script>alert(1)</script>", "Name")]
    [InlineData("x'; DROP TABLE Campaigns;--", "Name")]
    [InlineData("", "Name")]
    public async Task Post_invalid_name_returns_400_validation_problem(string name, string field)
    {
        var request = new CreateCampaignRequest(
            name,
            new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc));

        var response = await _client.PostAsJsonAsync("/api/campaigns", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains(field, problem!.Errors.Keys);
    }

    [Fact]
    public async Task Post_end_before_start_returns_400_and_writes_nothing()
    {
        factory.SqlRecorder.Clear();
        var request = new CreateCampaignRequest(
            "Backwards",
            new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));

        var response = await _client.PostAsJsonAsync("/api/campaigns", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(factory.SqlRecorder.Commands); // rejected before touching the database
    }

    [Fact]
    public async Task Api_responses_carry_security_headers()
    {
        var response = await _client.GetAsync("/api/campaigns/1");

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("default-src 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
    }
}
