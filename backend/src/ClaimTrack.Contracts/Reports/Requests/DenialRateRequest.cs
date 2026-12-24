using System.ComponentModel.DataAnnotations;

namespace ClaimTrack.Contracts.Reports.Requests;

/// <summary>The date range for the denial rate report. Both dates are included.</summary>
public record DenialRateRequest : IValidatableObject
{
    // Nullable so that leaving out a date is an error, not a silent 0001-01-01.

    /// <summary>The first submitted date to include.</summary>
    [Required]
    public DateOnly? FromDate { get; init; }

    /// <summary>The last submitted date to include.</summary>
    [Required]
    public DateOnly? ToDate { get; init; }

    /// <summary>Checks that the range isn't reversed.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ToDate < FromDate)
        {
            yield return new ValidationResult("To date can't be before the from date.", [nameof(ToDate)]);
        }
    }
}
