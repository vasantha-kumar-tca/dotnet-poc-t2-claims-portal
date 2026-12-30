namespace ClaimTrack.Contracts.Claims.Responses;

/// <summary>A claim in the list.</summary>
public record ClaimListItem
{
    /// <summary>The claim's id.</summary>
    public int Id { get; init; }

    /// <summary>The number assigned by the database, such as CLM-000501.</summary>
    public string ClaimNumber { get; init; } = string.Empty;

    /// <summary>The patient's first and last name.</summary>
    public string PatientName { get; init; } = string.Empty;

    /// <summary>The payer's name.</summary>
    public string PayerName { get; init; } = string.Empty;

    /// <summary>The day the patient received care.</summary>
    public DateOnly ServiceDate { get; init; }

    /// <summary>The day the claim was sent to the payer.</summary>
    public DateOnly SubmittedDate { get; init; }

    /// <summary>The amount charged to the payer.</summary>
    public decimal BilledAmount { get; init; }

    /// <summary>The amount received so far.</summary>
    public decimal PaidAmount { get; init; }

    /// <summary>The amount still owed: billed minus paid, or 0 once the claim is Paid or WrittenOff.</summary>
    public decimal Balance { get; init; }

    /// <summary>Submitted, Denied, Appealed, Paid or WrittenOff.</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>The name of the user who works the claim, or null if it is unassigned.</summary>
    public string? AssignedTo { get; init; }

    /// <summary>
    /// The version shown in this row, used to detect changes made by another user since the list was loaded.
    /// To edit or delete the claim, send it in double quotes as the If-Match header.
    /// </summary>
    public byte[] RowVersion { get; init; } = [];
}
