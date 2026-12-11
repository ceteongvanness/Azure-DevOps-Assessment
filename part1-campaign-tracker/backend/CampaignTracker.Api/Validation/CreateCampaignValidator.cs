using System.Text;
using System.Text.RegularExpressions;
using CampaignTracker.Api.Contracts;
using CampaignTracker.Api.Data;

namespace CampaignTracker.Api.Validation;

/// <summary>A request that has passed validation, with its values normalised and ready to persist.</summary>
public sealed record ValidCampaign(string Name, DateTime StartDateUtc, DateTime EndDateUtc);

/// <summary>
/// Validates and normalises <see cref="CreateCampaignRequest"/>.
/// Strategy: reject bad input rather than silently rewrite it (see SECURITY.md).
/// </summary>
public static partial class CreateCampaignValidator
{
    private static readonly DateTime MinDate = new(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime MaxDate = new(2100, 12, 31, 23, 59, 59, DateTimeKind.Utc);

    // Allowlist: letters (any language), combining marks, digits, spaces and a small set of
    // punctuation. Excludes < > " ` ; = { } \ and control characters, so markup and script
    // payloads cannot get in even if a future client renders the value unsafely.
    [GeneratedRegex(@"^[\p{L}\p{M}\p{N} .,'&()\-_:!?#/+]+$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex AllowedNameCharacters();

    public static (ValidCampaign? Value, Dictionary<string, string[]> Errors) Validate(CreateCampaignRequest? request)
    {
        var errors = new Dictionary<string, string[]>();

        if (request is null)
        {
            errors["body"] = ["A request body is required."];
            return (null, errors);
        }

        var name = NormaliseName(request.Name);
        var nameError = ValidateName(name);
        if (nameError is not null)
        {
            errors[nameof(CreateCampaignRequest.Name)] = [nameError];
        }

        DateTime? start = request.StartDate is { } s ? ToUtc(s) : null;
        DateTime? end = request.EndDate is { } e ? ToUtc(e) : null;

        if (start is null)
            errors[nameof(CreateCampaignRequest.StartDate)] = ["StartDate is required."];
        else if (start < MinDate || start > MaxDate)
            errors[nameof(CreateCampaignRequest.StartDate)] = ["StartDate must be between 2000-01-01 and 2100-12-31."];

        if (end is null)
            errors[nameof(CreateCampaignRequest.EndDate)] = ["EndDate is required."];
        else if (end < MinDate || end > MaxDate)
            errors[nameof(CreateCampaignRequest.EndDate)] = ["EndDate must be between 2000-01-01 and 2100-12-31."];
        else if (start is not null && end <= start)
            errors[nameof(CreateCampaignRequest.EndDate)] = ["EndDate must be after StartDate."];

        return errors.Count == 0
            ? (new ValidCampaign(name!, start!.Value, end!.Value), errors)
            : (null, errors);
    }

    private static string? NormaliseName(string? raw) =>
        // NFC normalisation stops visually identical strings being stored as different byte sequences.
        raw?.Trim().Normalize(NormalizationForm.FormC);

    private static string? ValidateName(string? name)
    {
        if (string.IsNullOrEmpty(name))
            return "Name is required.";
        if (name.Length > CampaignDbContext.NameMaxLength)
            return $"Name must be {CampaignDbContext.NameMaxLength} characters or fewer.";
        if (!AllowedNameCharacters().IsMatch(name))
            return "Name contains characters that are not allowed. Use letters, numbers, spaces and . , ' & ( ) - _ : ! ? # / +";
        // Formula / CSV injection: values beginning with these are executed by spreadsheet apps on export.
        if (name[0] is '+' or '-' or '@' or '=')
            return "Name must not start with '+', '-', '@' or '='.";
        return null;
    }

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc), // no offset supplied: the API contract is UTC
    };
}
