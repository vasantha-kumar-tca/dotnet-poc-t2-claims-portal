namespace ClaimTrack.Data.Reports;

/// <summary>Runs the report stored procedures.</summary>
public interface IReportQueries
{
    /// <summary>Gets the denial rate per payer for claims submitted in a date range, highest rate first.</summary>
    /// <param name="fromDate">The first submitted date to include.</param>
    /// <param name="toDate">The last submitted date to include.</param>
    /// <param name="cancellationToken">Cancels the query if the request is aborted.</param>
    /// <returns>One row per payer with claims in the range, or an empty list if there are none.</returns>
    Task<IReadOnlyList<DenialRateRow>> GetDenialRateByPayerAsync(DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken);

    /// <summary>Gets the open balance per payer, split by claim age, largest balance first.</summary>
    /// <param name="asOfDate">The date the claim ages are counted to. Claims submitted later are left out.</param>
    /// <param name="cancellationToken">Cancels the query if the request is aborted.</param>
    /// <returns>One row per payer with an open balance, or an empty list if there are none.</returns>
    Task<IReadOnlyList<ArAgingRow>> GetArAgingAsync(DateOnly asOfDate, CancellationToken cancellationToken);
}
