-- Payers: insurers that claims are billed to.
CREATE TABLE dbo.Payers
(
    PayerId          int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Payers PRIMARY KEY,
    PayerCode        varchar(10)       NOT NULL CONSTRAINT UX_Payers_PayerCode UNIQUE,
    Name             nvarchar(100)     NOT NULL CONSTRAINT UX_Payers_Name UNIQUE,
    PayerType        varchar(20)       NOT NULL CONSTRAINT CK_Payers_PayerType CHECK (PayerType IN ('Commercial', 'Medicare', 'Medicaid', 'Other')),
    Phone            varchar(20)       NULL,
    AppealWindowDays smallint          NOT NULL CONSTRAINT DF_Payers_AppealWindowDays DEFAULT (60)
                                                CONSTRAINT CK_Payers_AppealWindowDays CHECK (AppealWindowDays BETWEEN 1 AND 365),
    IsActive         bit               NOT NULL CONSTRAINT DF_Payers_IsActive  DEFAULT (1),
    RowVersion       rowversion        NOT NULL, -- optimistic concurrency
    CreatedAt        datetime2(0)      NOT NULL CONSTRAINT DF_Payers_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt        datetime2(0)      NOT NULL CONSTRAINT DF_Payers_UpdatedAt DEFAULT (SYSUTCDATETIME())
);
GO
