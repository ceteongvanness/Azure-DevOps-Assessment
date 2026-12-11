namespace CampaignTracker.Api.Contracts;

// Request/response shapes are separate from the EF entities so clients can never
// over-post fields such as Id or Events, and entities are never serialized directly.

/// <summary>Body of POST /api/campaigns. Fields are nullable so "missing" is a validation error, not a default value.</summary>
public sealed record CreateCampaignRequest(string? Name, DateTime? StartDate, DateTime? EndDate);

public sealed record CampaignDto(
    int Id,
    string Name,
    DateTime StartDate,
    DateTime EndDate,
    IReadOnlyList<EventDto> Events);

public sealed record EventDto(int Id, string EventType, DateTime Timestamp);
