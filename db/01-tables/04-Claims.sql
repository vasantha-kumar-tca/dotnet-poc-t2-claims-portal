-- Claims: one row per claim sent to a payer.
-- Depends on: ClaimNumberSequence, Patients, Payers, Users
CREATE TABLE dbo.Claims
(
    ClaimId          int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Claims PRIMARY KEY,
    ClaimNumber      varchar(20)       NOT NULL CONSTRAINT UX_Claims_ClaimNumber UNIQUE -- CLM-000001
                                                CONSTRAINT DF_Claims_ClaimNumber DEFAULT ('CLM-' + RIGHT('000000' + CAST(NEXT VALUE FOR dbo.ClaimNumberSequence AS varchar(6)), 6)),
    PatientId        int               NOT NULL CONSTRAINT FK_Claims_Patients REFERENCES dbo.Patients (PatientId),
    PayerId          int               NOT NULL CONSTRAINT FK_Claims_Payers REFERENCES dbo.Payers (PayerId),
    AssignedToUserId int               NULL CONSTRAINT FK_Claims_Users_AssignedTo REFERENCES dbo.Users (UserId),
    ServiceDate      date              NOT NULL,
    SubmittedDate    date              NOT NULL,
    BilledAmount     decimal(12,2)     NOT NULL CONSTRAINT CK_Claims_BilledAmount CHECK (BilledAmount > 0),
    PaidAmount       decimal(12,2)     NOT NULL CONSTRAINT DF_Claims_PaidAmount DEFAULT (0),
    Status           varchar(20)       NOT NULL CONSTRAINT CK_Claims_Status CHECK (Status IN ('Submitted', 'Denied', 'Appealed', 'Paid', 'WrittenOff')),
    RowVersion       rowversion        NOT NULL, -- optimistic concurrency
    CreatedAt        datetime2(0)      NOT NULL CONSTRAINT DF_Claims_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt        datetime2(0)      NOT NULL CONSTRAINT DF_Claims_UpdatedAt DEFAULT (SYSUTCDATETIME()),

    CONSTRAINT CK_Claims_SubmittedDate CHECK (SubmittedDate >= ServiceDate),
    CONSTRAINT CK_Claims_PaidAmount CHECK (PaidAmount >= 0 AND PaidAmount <= BilledAmount)
);
GO

CREATE INDEX IX_Claims_PatientId ON dbo.Claims (PatientId);
CREATE INDEX IX_Claims_PayerId ON dbo.Claims (PayerId);

-- Work queue
CREATE INDEX IX_Claims_AssignedToUserId_Status
    ON dbo.Claims (AssignedToUserId, Status)
    INCLUDE (SubmittedDate, BilledAmount, PaidAmount, PayerId, PatientId);

-- A/R aging: open claims only
CREATE INDEX IX_Claims_Open
    ON dbo.Claims (PayerId, SubmittedDate)
    INCLUDE (BilledAmount, PaidAmount)
    WHERE Status IN ('Submitted', 'Denied', 'Appealed');
GO
