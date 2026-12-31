using ClaimTrack.Contracts.Reports.Requests;
using ClaimTrack.Contracts.Reports.Responses;
using ClaimTrack.Data.Reports;

namespace ClaimTrack.Services.Reports;

/// <summary>Reads the reports from the stored procedures.</summary>
public class ReportService : IReportService
{
    private readonly IReportQueries _queries;

    public ReportService(IReportQueries queries)
    {
        _queries = queries;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DenialRateItem>> GetDenialRateByPayerAsync(DenialRateRequest request, CancellationToken cancellationToken)
    {
        var rows = await _queries.GetDenialRateByPayerAsync(request.FromDate!.Value, request.ToDate!.Value, cancellationToken);

        return rows
            .Select(r => new DenialRateItem
            {
                PayerId = r.PayerId,
                PayerName = r.PayerName,
                ClaimsSubmitted = r.ClaimsSubmitted,
                ClaimsDenied = r.ClaimsDenied,
                DenialRatePct = r.DenialRatePct,
                DenialRank = r.DenialRank
            })
            .ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ArAgingItem>> GetArAgingAsync(ArAgingRequest request, CancellationToken cancellationToken)
    {
        var rows = await _queries.GetArAgingAsync(request.AsOfDate!.Value, cancellationToken);

        return rows
            .Select(r => new ArAgingItem
            {
                PayerId = r.PayerId,
                PayerName = r.PayerName,
                Days0To30 = r.Days0To30,
                Days31To60 = r.Days31To60,
                Days61To90 = r.Days61To90,
                Days91To120 = r.Days91To120,
                DaysOver120 = r.DaysOver120,
                TotalBalance = r.TotalBalance,
                PctOfTotal = r.PctOfTotal
            })
            .ToList();
    }
}
