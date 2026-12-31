using System.Text.Json.Serialization;

namespace ClaimTrack.Contracts.Claims.Responses;

/// <summary>One claim with its denials and appeals, and the RowVersion needed to edit or delete it.</summary>
public record ClaimResponse
{
    /// <summary>The claim's id.</summary>
    public int Id { get; init; }

    /// <summary>The number assigned by the database, such as CLM-000501.</summary>
    public string ClaimNumber { get; init; } = string.Empty;

    /// <summary>The patient's id.</summary>
    public int PatientId { get; init; }

    /// <summary>The patient's first and last name.</summary>
    public string PatientName { get; init; } = string.Empty;

    /// <summary>The patient's medical record number.</summary>
    public string PatientMrn { get; init; } = string.Empty;

    /// <summary>The patient's date of birth.</summary>
    public DateOnly PatientDateOfBirth { get; init; }

    /// <summary>The id of the payer the claim is billed to.</summary>
    public int PayerId { get; init; }

    /// <summary>The payer's name.</summary>
    public string PayerName { get; init; } = string.Empty;

    /// <summary>The id of the user who works the claim, or null if it is unassigned.</summary>
    public int? AssignedToUserId { get; init; }

    /// <summary>The name of the user who works the claim, or null if it is unassigned.</summary>
    public string? AssignedTo { get; init; }

    /// <summary>The day the patient received care.</summary>
    public DateOnly ServiceDate { get; init; }

    /// <summary>The day the claim was sent to the payer.</summary>
    public DateOnly SubmittedDate { get; init; }

    /// <summary>The amount charged to the payer.</summary>
    public decimal BilledAmount { get; init; }

    /// <summary>The amount received so far.</summary>
    public decimal PaidAmount { get; init; }

    /// <summary>The amount still owed: billed minus paid, or 0 once the claim is Paid or WrittenOff.</summary>
    public decimal Balance => ClaimBalance.Calculate(Status, BilledAmount, PaidAmount);

    /// <summary>Submitted, Denied, Appealed, Paid or WrittenOff.</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>The claim's denials, newest first.</summary>
    public IReadOnlyList<DenialResponse> Denials { get; init; } = [];

    /// <summary>The current version, used to detect changes made by another user. The API sends it as the ETag header, not in the body.</summary>
    [JsonIgnore]
    public byte[] RowVersion { get; init; } = [];
}
