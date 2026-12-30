using System.Text.Json.Serialization;

namespace ClaimTrack.Contracts.Payers.Responses;

/// <summary>One payer, with the RowVersion needed to edit or delete it.</summary>
public record PayerResponse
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

    /// <summary>The current version, used to detect changes made by another user. The API sends it as the ETag header, not in the body.</summary>
    [JsonIgnore]
    public byte[] RowVersion { get; init; } = [];
}
