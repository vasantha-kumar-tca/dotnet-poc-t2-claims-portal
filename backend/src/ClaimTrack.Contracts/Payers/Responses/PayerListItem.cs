namespace ClaimTrack.Contracts.Payers.Responses;

/// <summary>A payer in the list. RowVersion is left out: an edit or delete starts from PayerResponse, loaded by id.</summary>
public record PayerListItem
{
    /// <summary>The payer's id.</summary>
    public int Id { get; init; }

    /// <summary>Short code that identifies the payer. It must be unique.</summary>
    public string Code { get; init; } = string.Empty;

    /// <summary>The payer's name. It must be unique.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Commercial, Medicare, Medicaid or Other.</summary>
    public string Type { get; init; } = string.Empty;

    /// <summary>The payer's phone number, if known.</summary>
    public string? Phone { get; init; }

    /// <summary>Days after a denial in which an appeal can be filed.</summary>
    public short AppealWindowDays { get; init; }

    /// <summary>Whether new claims can be billed to this payer.</summary>
    public bool IsActive { get; init; }
}
