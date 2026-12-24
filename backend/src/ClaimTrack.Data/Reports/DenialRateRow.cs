namespace ClaimTrack.Data.Reports;

/// <summary>One payer's row from usp_Report_DenialRateByPayer. Property names match the procedure's columns.</summary>
public record DenialRateRow
{
    /// <summary>The payer's id.</summary>
    public int PayerId { get; init; }

    /// <summary>The payer's name.</summary>
    public string PayerName { get; init; } = string.Empty;

    /// <summary>Number of claims submitted in the date range.</summary>
    public int ClaimsSubmitted { get; init; }

    /// <summary>How many of those claims have had at least one denial.</summary>
    public int ClaimsDenied { get; init; }

    /// <summary>Claims denied as a percentage of claims submitted.</summary>
    public decimal DenialRatePct { get; init; }

    /// <summary>
    /// Position by denial rate, where 1 is the highest. Ties share a rank.
    /// It is a long because SQL Server's RANK() returns bigint.
    /// </summary>
    public long DenialRank { get; init; }
}
