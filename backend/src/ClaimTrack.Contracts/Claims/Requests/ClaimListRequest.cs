using System.ComponentModel.DataAnnotations;

namespace ClaimTrack.Contracts.Claims.Requests;

/// <summary>Paging and filters for the claims list. A filter that is left out matches every claim.</summary>
public record ClaimListRequest
{
    /// <summary>The page to get, starting at 1.</summary>
    [Range(1, 1_000_000)]
    public int Page { get; init; } = 1;

    /// <summary>The number of claims on a page, up to 100.</summary>
    [Range(1, 100)]
    public int PageSize { get; init; } = 20;

    /// <summary>Only claims with this status.</summary>
    [AllowedValues(null, "Submitted", "Denied", "Appealed", "Paid", "WrittenOff",
        ErrorMessage = "Status must be Submitted, Denied, Appealed, Paid or WrittenOff.")]
    public string? Status { get; init; }

    /// <summary>Only claims billed to this payer.</summary>
    public int? PayerId { get; init; }
}
