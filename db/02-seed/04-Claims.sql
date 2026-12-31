-- Seed: 500 claims (CLM-000001 to CLM-000500), oldest first, submitted over the past 12 months.
-- Dates count back from today in the billing team's time zone (India), so the reports look current whenever this runs.
-- Claims are only Submitted or Paid: the other statuses need a denial record, and denials aren't seeded.
-- The % arithmetic spreads the values out but gives the same result on every run.
SET NOCOUNT ON;

DECLARE @Today date = CAST(SYSDATETIMEOFFSET() AT TIME ZONE 'India Standard Time' AS date);

WITH Numbers AS
(
    SELECT value AS n FROM GENERATE_SERIES(1, 500)
),
PatientList AS
(
    SELECT PatientId, PayerId, ROW_NUMBER() OVER (ORDER BY PatientId) - 1 AS Pos
    FROM dbo.Patients
),
BillerList AS
(
    SELECT UserId, ROW_NUMBER() OVER (ORDER BY UserId) - 1 AS Pos
    FROM dbo.Users
    WHERE Role = 'Biller'
),
Base AS
(
    SELECT
        num.n,
        pat.PatientId,
        pat.PayerId,
        b.UserId AS BillerId,
        364 - ((num.n - 1) * 365) / 500 AS AgeDays,
        CAST(75 + ((num.n * 7919) % 480000) / 100.0 AS decimal(12,2)) AS BilledAmount,
        (num.n * 61) % 100 AS Score -- 0-99, decides the status
    FROM Numbers AS num
    JOIN PatientList AS pat ON pat.Pos = (num.n * 37) % 150
    JOIN BillerList  AS b   ON b.Pos = ((num.n - 1) / 5) % 2
),
WithStatus AS
(
    SELECT
        *,
        CASE
            WHEN AgeDays < 35   AND Score < 80 THEN 'Submitted' -- most recent claims are still open
            WHEN AgeDays <= 150 AND Score < 40 THEN 'Submitted'
            WHEN Score < 10                    THEN 'Submitted' -- a few old ones, for the A/R aging report
            ELSE 'Paid'
        END AS Status
    FROM Base
)
INSERT dbo.Claims
    (ClaimNumber, PatientId, PayerId, AssignedToUserId, ServiceDate, SubmittedDate, BilledAmount, PaidAmount, Status)
SELECT
    'CLM-' + RIGHT('000000' + CAST(n AS varchar(6)), 6),
    PatientId,
    PayerId,
    BillerId,
    DATEADD(DAY, -(AgeDays + 1 + (n * 13) % 14), @Today),
    DATEADD(DAY, -AgeDays, @Today),
    BilledAmount,
    CASE Status WHEN 'Paid' THEN CAST(BilledAmount * (70 + (n % 4) * 10) / 100 AS decimal(12,2)) ELSE 0 END,
    Status
FROM WithStatus
ORDER BY n;

-- New claims continue from CLM-000501.
ALTER SEQUENCE dbo.ClaimNumberSequence RESTART WITH 501;
GO
