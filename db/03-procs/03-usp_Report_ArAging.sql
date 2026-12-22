-- usp_Report_ArAging: open balance per payer, split by claim age on a chosen date (F7.2).
-- Uses each claim's current status and paid amount, because no history is stored.
-- Payers with no open balance are left out.
-- The proc doesn't check roles: the API must allow Supervisors only.
CREATE OR ALTER PROCEDURE dbo.usp_Report_ArAging
    @AsOfDate date
AS
BEGIN
    SET NOCOUNT ON;

    -- One row per open claim, with its balance and age in days.
    WITH OpenClaims AS
    (
        SELECT
            c.PayerId,
            c.BilledAmount - c.PaidAmount             AS Balance,
            DATEDIFF(DAY, c.SubmittedDate, @AsOfDate) AS AgeDays
        FROM dbo.Claims AS c
        WHERE c.Status IN ('Submitted', 'Denied', 'Appealed') -- same filter as IX_Claims_Open
          AND c.SubmittedDate <= @AsOfDate
    ),
    -- One row per payer: each CASE keeps only the balances that belong in its bucket.
    PayerBuckets AS
    (
        SELECT
            PayerId,
            SUM(CASE WHEN AgeDays BETWEEN 0  AND 30  THEN Balance ELSE 0 END) AS Days0To30,
            SUM(CASE WHEN AgeDays BETWEEN 31 AND 60  THEN Balance ELSE 0 END) AS Days31To60,
            SUM(CASE WHEN AgeDays BETWEEN 61 AND 90  THEN Balance ELSE 0 END) AS Days61To90,
            SUM(CASE WHEN AgeDays BETWEEN 91 AND 120 THEN Balance ELSE 0 END) AS Days91To120,
            SUM(CASE WHEN AgeDays > 120              THEN Balance ELSE 0 END) AS DaysOver120,
            SUM(Balance)                                                      AS TotalBalance
        FROM OpenClaims
        GROUP BY PayerId
        HAVING SUM(Balance) > 0
    )
    SELECT
        p.PayerId,
        p.Name AS PayerName,
        b.Days0To30,
        b.Days31To60,
        b.Days61To90,
        b.Days91To120,
        b.DaysOver120,
        b.TotalBalance,
        CAST(100.0 * b.TotalBalance / SUM(b.TotalBalance) OVER () AS decimal(5,2)) AS PctOfTotal -- OVER () = total of all payers
    FROM PayerBuckets AS b
    JOIN dbo.Payers AS p ON p.PayerId = b.PayerId
    ORDER BY b.TotalBalance DESC, p.Name;
END;
GO
