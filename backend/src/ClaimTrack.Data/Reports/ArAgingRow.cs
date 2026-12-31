namespace ClaimTrack.Data.Reports;

/// <summary>One payer's row from usp_Report_ArAging. Property names match the procedure's columns.</summary>
public record ArAgingRow
{
    /// <summary>The payer's id.</summary>
    public int PayerId { get; init; }

    /// <summary>The payer's name.</summary>
    public string PayerName { get; init; } = string.Empty;

    /// <summary>Open balance on claims up to 30 days old.</summary>
    public decimal Days0To30 { get; init; }

    /// <summary>Open balance on claims 31 to 60 days old.</summary>
    public decimal Days31To60 { get; init; }

    /// <summary>Open balance on claims 61 to 90 days old.</summary>
    public decimal Days61To90 { get; init; }

    /// <summary>Open balance on claims 91 to 120 days old.</summary>
    public decimal Days91To120 { get; init; }

    /// <summary>Open balance on claims more than 120 days old.</summary>
    public decimal DaysOver120 { get; init; }

    /// <summary>The payer's open balance across all ages.</summary>
    public decimal TotalBalance { get; init; }

    /// <summary>The payer's share of the open balance of all payers, as a percentage.</summary>
    public decimal PctOfTotal { get; init; }
}
