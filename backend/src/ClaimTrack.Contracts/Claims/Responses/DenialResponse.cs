namespace ClaimTrack.Contracts.Claims.Responses;

/// <summary>A payer's refusal to pay a claim, with any appeals against it.</summary>
public record DenialResponse
{
    /// <summary>The denial's id.</summary>
    public int Id { get; init; }

    /// <summary>The payer's reason for the denial, such as CO-16.</summary>
    public string ReasonCode { get; init; } = string.Empty;

    /// <summary>The day the payer denied the claim.</summary>
    public DateOnly DeniedDate { get; init; }

    /// <summary>The amount the payer refused to pay.</summary>
    public decimal DeniedAmount { get; init; }

    /// <summary>A note about the denial, if one was added.</summary>
    public string? Note { get; init; }

    /// <summary>The last day an appeal can be filed.</summary>
    public DateOnly AppealDeadline { get; init; }

    /// <summary>The appeals against this denial, newest first.</summary>
    public IReadOnlyList<AppealResponse> Appeals { get; init; } = [];
}
