using System.ComponentModel.DataAnnotations;

namespace ClaimTrack.Contracts.Claims.Requests;

/// <summary>Paging and filters for the claims list. A filter that is left out matches every claim.</summary>
public record ClaimListRequest : IValidatableObject
{
    /// <summary>The page to get, starting at 1.</summary>
    [Range(1, 1_000_000)]
    public int Page { get; init; } = 1;

    /// <summary>The number of claims on a page, up to 100.</summary>
    [Range(1, 100)]
    public int PageSize { get; init; } = 20;

    /// <summary>Only claims with this status: Submitted, Denied, Appealed, Paid or WrittenOff.</summary>
    public string? Status { get; init; }

    /// <summary>Only claims billed to this payer.</summary>
    public int? PayerId { get; init; }

    /// <summary>Checks that the status is a known one.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Status is not null && !ClaimStatuses.All.Contains(Status))
        {
            yield return new ValidationResult(
                $"Status must be one of: {string.Join(", ", ClaimStatuses.All)}.", [nameof(Status)]);
        }
    }
}
