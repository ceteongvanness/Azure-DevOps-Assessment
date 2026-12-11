using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CampaignTracker.Api.Data;

/// <summary>Writes DateTime values as UTC and tags values read from the database as <see cref="DateTimeKind.Utc"/>.</summary>
public sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
    v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
