using CampaignTracker.Api.Contracts;
using CampaignTracker.Api.Validation;
using Xunit;

namespace CampaignTracker.Api.Tests;

public class CreateCampaignValidatorTests
{
    private static readonly DateTime Start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime End = Start.AddDays(5);

    [Theory]
    [InlineData("Spring Sale (EU) #2")]
    [InlineData("Été 促销 2026")]
    [InlineData("Q4: Buy 1 + Get 1!")]
    public void Accepts_valid_names(string name)
    {
        var (value, errors) = CreateCampaignValidator.Validate(new CreateCampaignRequest(name, Start, End));

        Assert.NotNull(value);
        Assert.Empty(errors);
    }

    [Fact]
    public void Trims_name_and_keeps_dates_utc()
    {
        var (value, _) = CreateCampaignValidator.Validate(
            new CreateCampaignRequest("  Launch  ", new DateTime(2026, 1, 1, 8, 0, 0, DateTimeKind.Unspecified), End));

        Assert.Equal("Launch", value!.Name);
        Assert.Equal(DateTimeKind.Utc, value.StartDateUtc.Kind);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Name_is_required(string? name) =>
        AssertRejected(new CreateCampaignRequest(name, Start, End), nameof(CreateCampaignRequest.Name));

    [Theory]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("<img src=x onerror=alert(1)>")]
    [InlineData("x'; DROP TABLE Campaigns;--")]
    [InlineData("=HYPERLINK(\"http://evil\")")]
    [InlineData("-5 discount")]
    [InlineData("Bad\u0000Name")]
    public void Rejects_unsafe_names(string name) =>
        AssertRejected(new CreateCampaignRequest(name, Start, End), nameof(CreateCampaignRequest.Name));

    [Fact]
    public void Rejects_name_over_max_length() =>
        AssertRejected(new CreateCampaignRequest(new string('a', 201), Start, End), nameof(CreateCampaignRequest.Name));

    [Fact]
    public void EndDate_must_be_after_StartDate()
    {
        AssertRejected(new CreateCampaignRequest("A", End, Start), nameof(CreateCampaignRequest.EndDate));
        AssertRejected(new CreateCampaignRequest("A", Start, Start), nameof(CreateCampaignRequest.EndDate));
    }

    [Fact]
    public void Dates_are_required()
    {
        var (value, errors) = CreateCampaignValidator.Validate(new CreateCampaignRequest("A", null, null));

        Assert.Null(value);
        Assert.Contains(nameof(CreateCampaignRequest.StartDate), errors.Keys);
        Assert.Contains(nameof(CreateCampaignRequest.EndDate), errors.Keys);
    }

    private static void AssertRejected(CreateCampaignRequest request, string field)
    {
        var (value, errors) = CreateCampaignValidator.Validate(request);

        Assert.Null(value);
        Assert.Contains(field, errors.Keys);
    }
}
