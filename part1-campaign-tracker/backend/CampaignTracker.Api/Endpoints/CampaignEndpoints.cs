using CampaignTracker.Api.Contracts;
using CampaignTracker.Api.Data;
using CampaignTracker.Api.Domain;
using CampaignTracker.Api.Validation;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CampaignTracker.Api.Endpoints;

public static class CampaignEndpoints
{
    public static IEndpointRouteBuilder MapCampaignEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/campaigns").WithTags("Campaigns");

        group.MapGet("/{id:int}", GetCampaignById).WithName(nameof(GetCampaignById));
        group.MapPost("/", CreateCampaign);

        return app;
    }

    /// <summary>
    /// GET /api/campaigns/{id}
    /// One SQL round trip: the projection makes EF Core fetch the campaign and its events
    /// together (a LEFT JOIN), so there is no per-event query (no N+1) and no lazy loading.
    /// AsNoTracking skips change-tracking overhead because this is read-only.
    /// </summary>
    public static async Task<Results<Ok<CampaignDto>, NotFound>> GetCampaignById(
        int id, CampaignDbContext db, CancellationToken ct)
    {
        var campaign = await db.Campaigns
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CampaignDto(
                c.Id,
                c.Name,
                c.StartDate,
                c.EndDate,
                c.Events
                    .OrderBy(e => e.Timestamp)
                    .Select(e => new EventDto(e.Id, e.EventType, e.Timestamp))
                    .ToList()))
            .FirstOrDefaultAsync(ct);

        return campaign is null ? TypedResults.NotFound() : TypedResults.Ok(campaign);
    }

    /// <summary>
    /// POST /api/campaigns
    /// Validates and normalises input, then saves through EF Core (parameterised SQL only).
    /// </summary>
    public static async Task<Results<Created<CampaignDto>, ValidationProblem>> CreateCampaign(
        CreateCampaignRequest request, CampaignDbContext db, CancellationToken ct)
    {
        var (valid, errors) = CreateCampaignValidator.Validate(request);
        if (valid is null)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var campaign = new Campaign
        {
            Name = valid.Name,
            StartDate = valid.StartDateUtc,
            EndDate = valid.EndDateUtc,
        };

        db.Campaigns.Add(campaign);
        await db.SaveChangesAsync(ct);

        var dto = new CampaignDto(campaign.Id, campaign.Name, campaign.StartDate, campaign.EndDate, []);
        return TypedResults.Created($"/api/campaigns/{campaign.Id}", dto);
    }
}
