using System.ComponentModel.DataAnnotations;

namespace ClaimTrack.Contracts.Payers.Requests;

/// <summary>The details of a new payer.</summary>
public record CreatePayerRequest
{
    /// <summary>Short code that identifies the payer. It must be unique.</summary>
    [Required, StringLength(10)]
    public string Code { get; init; } = string.Empty;

    /// <summary>The payer's name. It must be unique.</summary>
    [Required, StringLength(100)]
    public string Name { get; init; } = string.Empty;

    /// <summary>Commercial, Medicare, Medicaid or Other.</summary>
    [Required]
    [AllowedValues("Commercial", "Medicare", "Medicaid", "Other",
        ErrorMessage = "Type must be Commercial, Medicare, Medicaid or Other.")]
    public string Type { get; init; } = string.Empty;

    /// <summary>The payer's phone number, if known.</summary>
    [StringLength(20)]
    public string? Phone { get; init; }

    /// <summary>Days after a denial in which an appeal can be filed. Defaults to 60.</summary>
    [Range(1, 365)]
    public short AppealWindowDays { get; init; } = 60;

    /// <summary>Whether new claims can be billed to this payer. Defaults to true.</summary>
    public bool IsActive { get; init; } = true;
}
