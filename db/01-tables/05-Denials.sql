-- Denials: a payer's refusal of a claim.
-- Depends on: Claims, Users
CREATE TABLE dbo.Denials
(
    DenialId        int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Denials PRIMARY KEY,
    ClaimId         int               NOT NULL CONSTRAINT FK_Denials_Claims REFERENCES dbo.Claims (ClaimId),
    ReasonCode      varchar(10)       NOT NULL, -- e.g. CO-16
    DeniedDate      date              NOT NULL,
    DeniedAmount    decimal(12,2)     NOT NULL CONSTRAINT CK_Denials_DeniedAmount CHECK (DeniedAmount > 0),
    DenialNote      nvarchar(2000)    NULL,
    AppealDeadline  date              NOT NULL, -- DeniedDate + the payer's appeal window, set on creation
    CreatedByUserId int               NOT NULL CONSTRAINT FK_Denials_Users_CreatedBy REFERENCES dbo.Users (UserId),
    CreatedAt       datetime2(0)      NOT NULL CONSTRAINT DF_Denials_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt       datetime2(0)      NOT NULL CONSTRAINT DF_Denials_UpdatedAt DEFAULT (SYSUTCDATETIME())
);
GO

CREATE INDEX IX_Denials_ClaimId ON dbo.Denials (ClaimId) INCLUDE (DeniedDate, AppealDeadline);
GO
