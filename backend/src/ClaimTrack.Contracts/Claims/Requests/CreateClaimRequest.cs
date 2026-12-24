using System.ComponentModel.DataAnnotations;

namespace ClaimTrack.Contracts.Claims.Requests;

/// <summary>The details of a new claim.</summary>
public record CreateClaimRequest : IValidatableObject
{
    // Nullable so that leaving out a value is an error, not a silent 0 or 0001-01-01.

    /// <summary>The patient's id.</summary>
    [Required]
    public int? PatientId { get; init; }

    /// <summary>The id of the payer the claim is billed to. The payer must be active.</summary>
    [Required]
    public int? PayerId { get; init; }

    /// <summary>The id of the user who works the claim. The user must be active.</summary>
    [Required]
    public int? AssignedToUserId { get; init; }

    /// <summary>The day the patient received care.</summary>
    [Required]
    public DateOnly? ServiceDate { get; init; }

    /// <summary>The day the claim was sent to the payer. Defaults to today.</summary>
    public DateOnly SubmittedDate { get; init; } = DateOnly.FromDateTime(DateTime.Today);

    /// <summary>The amount charged to the payer.</summary>
    [Required]
    public decimal? BilledAmount { get; init; }

    /// <summary>Checks the rules that attributes can't express, such as comparing the two dates.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        ClaimRequestRules.Validate(ServiceDate, SubmittedDate, BilledAmount);
}
