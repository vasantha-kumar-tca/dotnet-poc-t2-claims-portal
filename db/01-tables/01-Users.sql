-- Users: people who sign in to ClaimTrack.
CREATE TABLE dbo.Users
(
    UserId       int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    UserName     varchar(50)       NOT NULL CONSTRAINT UX_Users_UserName UNIQUE,
    DisplayName  nvarchar(100)     NOT NULL,
    PasswordHash varchar(200)      NOT NULL, -- ASP.NET PasswordHasher output
    Role         varchar(20)       NOT NULL CONSTRAINT CK_Users_Role CHECK (Role IN ('Biller', 'Supervisor')),
    IsActive     bit               NOT NULL CONSTRAINT DF_Users_IsActive  DEFAULT (1),
    CreatedAt    datetime2(0)      NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt    datetime2(0)      NOT NULL CONSTRAINT DF_Users_UpdatedAt DEFAULT (SYSUTCDATETIME())
);
GO
