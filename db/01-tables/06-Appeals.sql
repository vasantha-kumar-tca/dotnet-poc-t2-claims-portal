-- Appeals: challenges to a denial. A denial can be appealed again after a lost appeal.
-- An appeal must be filed by Denials.AppealDeadline; ClaimTrack.Services checks that.
-- Depends on: Denials, Users
CREATE TABLE dbo.Appeals
(
    AppealId        int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Appeals PRIMARY KEY,
    DenialId        int               NOT NULL CONSTRAINT FK_Appeals_Denials REFERENCES dbo.Denials (DenialId),
    AppealDate      date              NOT NULL,
    AppealNote      nvarchar(2000)    NOT NULL,
    Outcome         varchar(10)       NOT NULL CONSTRAINT DF_Appeals_Outcome DEFAULT ('Pending')
                                               CONSTRAINT CK_Appeals_Outcome CHECK (Outcome IN ('Pending', 'Won', 'Lost')),
    CreatedByUserId int               NOT NULL CONSTRAINT FK_Appeals_Users_CreatedBy REFERENCES dbo.Users (UserId),
    CreatedAt       datetime2(0)      NOT NULL CONSTRAINT DF_Appeals_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt       datetime2(0)      NOT NULL CONSTRAINT DF_Appeals_UpdatedAt DEFAULT (SYSUTCDATETIME())
);
GO

CREATE INDEX IX_Appeals_DenialId ON dbo.Appeals (DenialId);

-- Only one pending appeal per denial
CREATE UNIQUE INDEX UX_Appeals_DenialId_Pending
    ON dbo.Appeals (DenialId)
    WHERE Outcome = 'Pending';
GO
