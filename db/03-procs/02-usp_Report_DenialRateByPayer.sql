-- usp_Report_DenialRateByPayer: denial rate per payer for claims submitted in a date range (F7.1).
-- Both dates are included. Payers with no claims in the range are left out.
-- The proc doesn't check roles: the API must allow Supervisors only.
CREATE OR ALTER PROCEDURE dbo.usp_Report_DenialRateByPayer
    @FromDate date,
    @ToDate   date
AS
BEGIN
    SET NOCOUNT ON;

    -- One row per claim. A claim counts as denied if it ever had a denial, whatever its status is now.
    WITH ClaimsInRange AS
    (
        SELECT
            c.PayerId,
            CASE WHEN EXISTS (SELECT 1 FROM dbo.Denials AS d WHERE d.ClaimId = c.ClaimId)
                 THEN 1 ELSE 0 END AS WasDenied
        FROM dbo.Claims AS c
        WHERE c.SubmittedDate BETWEEN @FromDate AND @ToDate
    ),
    PayerTotals AS
    (
        SELECT
            PayerId,
            COUNT(*)       AS ClaimsSubmitted,
            SUM(WasDenied) AS ClaimsDenied,
            CAST(100.0 * SUM(WasDenied) / COUNT(*) AS decimal(5,2)) AS DenialRatePct -- 100.0 avoids integer division
        FROM ClaimsInRange
        GROUP BY PayerId
    )
    SELECT
        p.PayerId,
        p.Name AS PayerName,
        t.ClaimsSubmitted,
        t.ClaimsDenied,
        t.DenialRatePct,
        RANK() OVER (ORDER BY t.DenialRatePct DESC) AS DenialRank -- 1 = highest rate; ties share a rank
    FROM PayerTotals AS t
    JOIN dbo.Payers AS p ON p.PayerId = t.PayerId
    ORDER BY DenialRank, p.Name;
END;
GO
