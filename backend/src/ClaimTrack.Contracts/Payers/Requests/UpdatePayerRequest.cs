using System.ComponentModel.DataAnnotations;

namespace ClaimTrack.Contracts.Payers.Requests;

/// <summary>The new values for a payer. Every value replaces the saved one.</summary>
public record UpdatePayerRequest
{
    // The Code and Phone columns are varchar, which would save other characters as "?" without an error.

    /// <summary>Short code that identifies the payer. It must be unique, and use only unaccented letters, digits, spaces and common symbols.</summary>
    [Required, StringLength(10)]
    [RegularExpression("[ -~]*", ErrorMessage = "Code can only contain unaccented letters, digits, spaces and common symbols.")]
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
    [RegularExpression("[ -~]*", ErrorMessage = "Phone can only contain unaccented letters, digits, spaces and common symbols.")]
    public string? Phone { get; init; }

    // Nullable so that leaving out a value is an error, not a silent 0 or false.

    /// <summary>Days after a denial in which an appeal can be filed.</summary>
    [Required, Range(1, 365)]
    public short? AppealWindowDays { get; init; }

    /// <summary>Whether new claims can be billed to this payer.</summary>
    [Required]
    public bool? IsActive { get; init; }
}
