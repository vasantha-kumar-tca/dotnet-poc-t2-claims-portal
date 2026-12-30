-- Patients: synthetic data only. PayerId is the patient's primary insurance.
-- DateOfBirth can't be in the future. ClaimTrack.Services must check that, because the database
-- server's date can differ from the billing team's (India).
-- Depends on: Payers
CREATE TABLE dbo.Patients
(
    PatientId   int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Patients PRIMARY KEY,
    Mrn         varchar(20)       NOT NULL CONSTRAINT UX_Patients_Mrn UNIQUE,
    FirstName   nvarchar(50)      NOT NULL,
    LastName    nvarchar(50)      NOT NULL,
    DateOfBirth date              NOT NULL,
    Gender      char(1)           NOT NULL CONSTRAINT CK_Patients_Gender CHECK (Gender IN ('M', 'F', 'U')),
    PayerId     int               NOT NULL CONSTRAINT FK_Patients_Payers REFERENCES dbo.Payers (PayerId),
    MemberId    varchar(30)       NOT NULL,
    CreatedAt   datetime2(0)      NOT NULL CONSTRAINT DF_Patients_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt   datetime2(0)      NOT NULL CONSTRAINT DF_Patients_UpdatedAt DEFAULT (SYSUTCDATETIME())
);
GO

CREATE INDEX IX_Patients_PayerId ON dbo.Patients (PayerId);
GO
