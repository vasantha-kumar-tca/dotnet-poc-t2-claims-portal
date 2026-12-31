using ClaimTrack.Contracts.Reports.Requests;
using ClaimTrack.Contracts.Reports.Responses;

namespace ClaimTrack.Services.Reports;

/// <summary>Reads the denial rate and A/R aging reports.</summary>
public interface IReportService
{
    /// <summary>Gets the denial rate per payer for claims submitted in a date range, highest rate first.</summary>
    /// <param name="request">The date range. It must already be validated.</param>
    /// <param name="cancellationToken">Cancels the query if the request is aborted.</param>
    /// <returns>One item per payer with claims in the range, or an empty list if there are none.</returns>
    Task<IReadOnlyList<DenialRateItem>> GetDenialRateByPayerAsync(DenialRateRequest request, CancellationToken cancellationToken);

    /// <summary>Gets the open balance per payer, split by claim age, largest balance first.</summary>
    /// <param name="request">The as-of date. It must already be validated.</param>
    /// <param name="cancellationToken">Cancels the query if the request is aborted.</param>
    /// <returns>One item per payer with an open balance, or an empty list if there are none.</returns>
    Task<IReadOnlyList<ArAgingItem>> GetArAgingAsync(ArAgingRequest request, CancellationToken cancellationToken);
}
