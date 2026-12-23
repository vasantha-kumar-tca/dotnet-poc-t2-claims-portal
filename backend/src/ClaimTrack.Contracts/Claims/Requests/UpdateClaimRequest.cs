using System.ComponentModel.DataAnnotations;

namespace ClaimTrack.Contracts.Claims.Requests;

/// <summary>The new values for a claim. Every value replaces the saved one.</summary>
public record UpdateClaimRequest : IValidatableObject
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

    /// <summary>The day the claim was sent to the payer.</summary>
    [Required]
    public DateOnly? SubmittedDate { get; init; }

    /// <summary>The amount charged to the payer.</summary>
    [Required]
    public decimal? BilledAmount { get; init; }

    /// <summary>The version from when the record was opened, used to detect changes made by another user.</summary>
    [Required]
    public byte[]? RowVersion { get; init; }

    /// <summary>Checks the rules that attributes can't express, such as comparing the two dates.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        ClaimRequestRules.Validate(ServiceDate, SubmittedDate, BilledAmount);
}
