using System.Net.Http.Json;

using ClaimTrack.Contracts.Reports.Responses;

namespace ClaimTrack.IntegrationTests;

/// <summary>Checks the report totals and the work queue order against a real database.</summary>
/// <remarks>Each test uses its own years, long before the seed data, so it sees only the claims it adds.</remarks>
[Collection(ApiCollection.Name)]
public class ReportsApiTests(ApiFixture api)
{
    [Fact]
    public async Task ArAging_PutsEachOpenBalanceInItsBucket()
    {
        // Ages on 2001-12-31: 0, 30, 31, 60, 61, 90, 91, 120 and 121 days. The amounts show which claim went where.
        await api.ExecuteAsync("""
            DECLARE @AsOf date = '2001-12-31';
            INSERT dbo.Claims (PatientId, PayerId, ServiceDate, SubmittedDate, BilledAmount, PaidAmount, Status)
            SELECT 1, v.PayerId, '2001-01-01', DATEADD(DAY, -v.Age, @AsOf), v.Billed, v.Paid, v.Status
            FROM (VALUES
                (1, 0,     1, 0, 'Submitted'), (1, 30,    2, 0, 'Denied'),
                (1, 31,    4, 0, 'Appealed'),  (1, 60,    8, 0, 'Submitted'),
                (1, 61,   16, 0, 'Submitted'), (1, 90,   32, 0, 'Submitted'),
                (1, 91,   64, 0, 'Submitted'), (1, 120, 128, 0, 'Submitted'),
                (1, 121, 256, 0, 'Submitted'),
                (2, 10,  511, 0, 'Submitted'),
                (1, 10, 5000, 4000, 'Paid'),   (1, 10, 5000, 0, 'WrittenOff'), -- closed, so left out
                (1, -1, 5000, 0, 'Submitted')                                  -- submitted after the as-of date
            ) AS v (PayerId, Age, Billed, Paid, Status);
            """);

        var items = await api.Client.GetFromJsonAsync<List<ArAgingItem>>("/api/reports/ar-aging?asOfDate=2001-12-31");

        Assert.Equal(2, items!.Count);
        var payer = Assert.Single(items, i => i.PayerId == 1);
        Assert.Equal(
            (3m, 12m, 48m, 192m, 256m, 511m, 50m),
            (payer.Days0To30, payer.Days31To60, payer.Days61To90, payer.Days91To120, payer.DaysOver120, payer.TotalBalance, payer.PctOfTotal));
    }

    [Fact]
    public async Task DenialRate_CountsEachDeniedClaimOnceAndRanksHighestFirst()
    {
        // Payer 1: 1 of 3 claims denied, twice. Payer 2: 1 of 1. The last two claims are just outside the range.
        await api.ExecuteAsync("""
            INSERT dbo.Claims (ClaimNumber, PatientId, PayerId, ServiceDate, SubmittedDate, BilledAmount, Status)
            VALUES ('RATE-1', 1, 1, '1990-01-01', '1991-01-01', 10, 'Paid'),
                   ('RATE-2', 1, 1, '1990-01-01', '1991-06-01', 10, 'Submitted'),
                   ('RATE-3', 1, 1, '1990-01-01', '1991-12-31', 10, 'Submitted'),
                   ('RATE-4', 1, 2, '1990-01-01', '1991-06-01', 10, 'Denied'),
                   ('RATE-5', 1, 1, '1990-01-01', '1990-12-31', 10, 'Denied'),
                   ('RATE-6', 1, 1, '1990-01-01', '1992-01-01', 10, 'Denied');
            INSERT dbo.Denials (ClaimId, ReasonCode, DeniedDate, DeniedAmount, AppealDeadline, CreatedByUserId)
            SELECT c.ClaimId, 'CO-16', '1992-01-02', 10, '1992-03-01', 1
            FROM dbo.Claims AS c
            JOIN (VALUES ('RATE-1'), ('RATE-1'), ('RATE-4'), ('RATE-5'), ('RATE-6')) AS v (ClaimNumber) ON v.ClaimNumber = c.ClaimNumber;
            """);

        var items = await api.Client.GetFromJsonAsync<List<DenialRateItem>>("/api/reports/denial-rate?fromDate=1991-01-01&toDate=1991-12-31");

        Assert.Equal(
            [(2, 1, 1, 100m, 1L), (1, 3, 1, 33.33m, 2L)],
            items!.Select(i => (i.PayerId, i.ClaimsSubmitted, i.ClaimsDenied, i.DenialRatePct, i.DenialRank)));
    }

    [Fact]
    public async Task WorkQueue_ShowsNearestDeadlineFirstAndFlagsOnlyPassedOnes()
    {
        await api.ExecuteAsync("""
            INSERT dbo.Claims (ClaimNumber, PatientId, PayerId, ServiceDate, SubmittedDate, BilledAmount, Status)
            VALUES ('QUEUE-NEW', 1, 1, '1980-01-01', '1980-01-03', 10, 'Submitted'),
                   ('QUEUE-OLD', 1, 1, '1980-01-01', '1980-01-02', 10, 'Appealed'),
                   ('QUEUE-DUE', 1, 1, '1980-01-01', '1980-01-02', 10, 'Denied'),
                   ('QUEUE-LATE', 1, 1, '1980-01-01', '1980-01-03', 10, 'Denied'),
                   ('QUEUE-PAID', 1, 1, '1980-01-01', '1980-01-01', 10, 'Paid');
            INSERT dbo.Denials (ClaimId, ReasonCode, DeniedDate, DeniedAmount, AppealDeadline, CreatedByUserId)
            SELECT ClaimId, 'CO-16', '1980-01-04', 10, CASE ClaimNumber WHEN 'QUEUE-LATE' THEN '1980-02-01' ELSE '1980-02-02' END, 1
            FROM dbo.Claims
            WHERE ClaimNumber IN ('QUEUE-DUE', 'QUEUE-LATE');
            """);

        Assert.Equal(
            [("QUEUE-LATE", true), ("QUEUE-DUE", false), ("QUEUE-OLD", false), ("QUEUE-NEW", false)],
            await SearchWorkQueueAsync("QUEUE-"));
    }

    [Theory]
    [InlineData("WILD%", "WILD%A")]
    [InlineData("WILD_", "WILD_B")]
    [InlineData("WILD[", "WILD[C]")]
    [InlineData(@"WILD\", @"WILD\D")]
    public async Task WorkQueue_SearchTextWithWildcards_MatchesOnlyThatText(string search, string expected)
    {
        await api.ExecuteAsync("""
            INSERT dbo.Claims (ClaimNumber, PatientId, PayerId, ServiceDate, SubmittedDate, BilledAmount, Status)
            SELECT v.ClaimNumber, 1, 1, '1970-01-01', '1970-01-01', 10, 'Submitted'
            FROM (VALUES ('WILD%A'), ('WILD_B'), ('WILD[C]'), ('WILD\D')) AS v (ClaimNumber)
            WHERE NOT EXISTS (SELECT 1 FROM dbo.Claims AS c WHERE c.ClaimNumber = v.ClaimNumber);
            """);

        Assert.Equal([(expected, false)], await SearchWorkQueueAsync(search));
    }

    private async Task<List<(string ClaimNumber, bool IsOverdue)>> SearchWorkQueueAsync(string search)
    {
        await using var connection = await api.OpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "EXEC dbo.usp_Claims_GetWorkQueue @BusinessDate = '1980-02-02', @Search = @Search";
        command.Parameters.AddWithValue("@Search", search);
        await using var reader = await command.ExecuteReaderAsync();

        var rows = new List<(string, bool)>();

        while (await reader.ReadAsync())
        {
            rows.Add(((string)reader["ClaimNumber"], (bool)reader["IsOverdue"]));
        }

        return rows;
    }
}
