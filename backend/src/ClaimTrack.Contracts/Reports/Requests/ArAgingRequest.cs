using System.ComponentModel.DataAnnotations;

namespace ClaimTrack.Contracts.Reports.Requests;

/// <summary>The date for the A/R aging report.</summary>
public record ArAgingRequest
{
    // Nullable so that leaving out the date is an error, not a silent 0001-01-01.

    /// <summary>The date the claim ages are counted to. Claims submitted later are left out.</summary>
    [Required]
    public DateOnly? AsOfDate { get; init; }
}
