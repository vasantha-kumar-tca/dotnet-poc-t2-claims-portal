namespace ClaimTrack.Contracts.Claims.Responses;

/// <summary>An appeal against a denial.</summary>
public record AppealResponse
{
    /// <summary>The appeal's id.</summary>
    public int Id { get; init; }

    /// <summary>The day the appeal was filed.</summary>
    public DateOnly AppealDate { get; init; }

    /// <summary>The reason given for the appeal.</summary>
    public string Note { get; init; } = string.Empty;

    /// <summary>Pending, Won or Lost.</summary>
    public string Outcome { get; init; } = string.Empty;
}
