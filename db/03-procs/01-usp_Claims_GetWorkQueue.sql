-- usp_Claims_GetWorkQueue: one page of open claims, most urgent first.
-- A NULL filter means "don't filter by this". The proc doesn't check roles:
-- the API must pass @AssignedToUserId for a Biller.
-- @BusinessDate is today in the billing team's time zone (India). The API passes it in, because the
-- database server's clock may be in UTC. Compare it only with date columns such as AppealDeadline,
-- not with the UTC columns CreatedAt and UpdatedAt.
-- TotalCount is on each row, so a page past the end returns no rows and no total.
CREATE OR ALTER PROCEDURE dbo.usp_Claims_GetWorkQueue
    @BusinessDate     date,
    @AssignedToUserId int           = NULL,
    @Status           varchar(20)   = NULL,
    @PayerId          int           = NULL,
    @Search           nvarchar(100) = NULL, -- start of the claim number, or any part of the patient's full name
    @PageNumber       int           = 1,
    @PageSize         int           = 20
AS
BEGIN
    SET NOCOUNT ON;

    -- %, _ and [ are wildcards in LIKE. Escape them, so they match only themselves.
    DECLARE @SearchText nvarchar(200) =
        REPLACE(REPLACE(REPLACE(REPLACE(@Search, N'\', N'\\'), N'%', N'\%'), N'_', N'\_'), N'[', N'\[');

    SELECT
        c.ClaimId,
        c.ClaimNumber,
        pat.FirstName + N' ' + pat.LastName AS PatientName,
        pay.Name                            AS PayerName,
        c.Status,
        c.SubmittedDate,
        c.BilledAmount,
        c.PaidAmount,
        c.BilledAmount - c.PaidAmount       AS Balance,
        d.AppealDeadline,
        CAST(CASE WHEN c.Status = 'Denied' AND d.AppealDeadline < @BusinessDate THEN 1 ELSE 0 END AS bit) AS IsOverdue,
        u.DisplayName                       AS AssignedTo,
        COUNT(*) OVER ()                    AS TotalCount -- matching claims on all pages
    FROM dbo.Claims AS c
    JOIN dbo.Patients AS pat ON pat.PatientId = c.PatientId
    JOIN dbo.Payers   AS pay ON pay.PayerId   = c.PayerId
    LEFT JOIN dbo.Users   AS u ON u.UserId  = c.AssignedToUserId -- a claim can be unassigned
    OUTER APPLY -- latest denial only, so each claim is one row; Submitted claims have none
    (
        SELECT TOP (1) dn.AppealDeadline
        FROM dbo.Denials AS dn
        WHERE dn.ClaimId = c.ClaimId
        ORDER BY dn.DeniedDate DESC, dn.DenialId DESC
    ) AS d
    WHERE c.Status IN ('Submitted', 'Denied', 'Appealed')
      AND (@AssignedToUserId IS NULL OR c.AssignedToUserId = @AssignedToUserId)
      AND (@Status  IS NULL OR c.Status  = @Status)
      AND (@PayerId IS NULL OR c.PayerId = @PayerId)
      AND (@Search  IS NULL
           OR c.ClaimNumber LIKE @SearchText + N'%' ESCAPE N'\'
           OR pat.FirstName + N' ' + pat.LastName LIKE N'%' + @SearchText + N'%' ESCAPE N'\')
    ORDER BY
        CASE WHEN c.Status = 'Denied' THEN 0 ELSE 1 END,         -- denied claims first
        CASE WHEN c.Status = 'Denied' THEN d.AppealDeadline END, -- nearest deadline first
        c.SubmittedDate,                                         -- then oldest first
        c.ClaimId                                                -- keeps the order fixed between pages
    OFFSET (@PageNumber - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END;
GO
