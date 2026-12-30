using System.ComponentModel.DataAnnotations;

namespace ClaimTrack.Contracts.Claims.Requests;

/// <summary>The new values for a claim. Every value replaces the saved one.</summary>
public record UpdateClaimRequest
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
    [CustomValidation(typeof(ClaimRequestRules), nameof(ClaimRequestRules.CheckServiceDate))]
    public DateOnly? ServiceDate { get; init; }

    /// <summary>The day the claim was sent to the payer.</summary>
    [Required]
    [CustomValidation(typeof(ClaimRequestRules), nameof(ClaimRequestRules.CheckSubmittedDate))]
    public DateOnly? SubmittedDate { get; init; }

    /// <summary>The amount charged to the payer.</summary>
    [Required]
    [CustomValidation(typeof(ClaimRequestRules), nameof(ClaimRequestRules.CheckBilledAmount))]
    public decimal? BilledAmount { get; init; }
}
