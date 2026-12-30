# ClaimTrack — Database ER Diagram

> **Source:** the table scripts in [`db/01-tables`](../../db/01-tables) and the later changes in [`db/04-changes`](../../db/04-changes). If this page and the scripts disagree, the scripts are right.

```mermaid
erDiagram
    Users |o--o{ Claims : "assigned to"
    Users ||--o{ Denials : "created by"
    Payers ||--o{ Patients : "primary insurance"
    Payers ||--o{ Claims : "billed to"
    Patients ||--o{ Claims : "has"
    Claims ||--o{ Denials : "receives"
    Denials ||--o{ Appeals : "appealed by"
    Users ||--o{ Appeals : "created by"

    Users {
        int UserId PK
        varchar UserName UK "50"
        nvarchar DisplayName "100"
        varchar PasswordHash "200, ASP.NET PasswordHasher"
        varchar Role "20, Biller | Supervisor"
        bit IsActive "default 1"
        datetime2 CreatedAt "0, UTC, default now"
        datetime2 UpdatedAt "0, UTC, default now"
    }

    Payers {
        int PayerId PK
        varchar PayerCode UK "10"
        nvarchar Name UK "100"
        varchar PayerType "20, Commercial | Medicare | Medicaid | Other"
        varchar Phone "20, nullable"
        smallint AppealWindowDays "range 1-365, default 60"
        bit IsActive "default 1"
        rowversion RowVersion "optimistic concurrency"
        datetime2 CreatedAt "0, UTC, default now"
        datetime2 UpdatedAt "0, UTC, default now"
    }

    Patients {
        int PatientId PK
        varchar Mrn UK "20"
        nvarchar FirstName "50"
        nvarchar LastName "50"
        date DateOfBirth "not in future, checked in ClaimTrack.Services"
        char Gender "1, M | F | U"
        int PayerId FK "primary insurance"
        varchar MemberId "30"
        datetime2 CreatedAt "0, UTC, default now"
        datetime2 UpdatedAt "0, UTC, default now"
    }

    Claims {
        int ClaimId PK
        varchar ClaimNumber UK "20, default CLM-000001 from sequence"
        int PatientId FK
        int PayerId FK
        int AssignedToUserId FK "nullable"
        date ServiceDate
        date SubmittedDate ">= ServiceDate"
        decimal BilledAmount "12,2 - greater than 0"
        decimal PaidAmount "12,2 - 0 to BilledAmount, default 0"
        varchar Status "20, Submitted | Denied | Appealed | Paid | WrittenOff"
        rowversion RowVersion "optimistic concurrency"
        datetime2 CreatedAt "0, UTC, default now"
        datetime2 UpdatedAt "0, UTC, default now"
    }

    Denials {
        int DenialId PK
        int ClaimId FK
        varchar ReasonCode "10, e.g. CO-16"
        date DeniedDate
        decimal DeniedAmount "12,2 - greater than 0"
        nvarchar DenialNote "2000, nullable"
        date AppealDeadline "stored: DeniedDate + payer window"
        int CreatedByUserId FK
        datetime2 CreatedAt "0, UTC, default now"
        datetime2 UpdatedAt "0, UTC, default now"
    }

    Appeals {
        int AppealId PK
        int DenialId FK
        date AppealDate "on or before the denial's AppealDeadline"
        nvarchar AppealNote "2000"
        varchar Outcome "10, Pending | Won | Lost, default Pending"
        int CreatedByUserId FK
        datetime2 CreatedAt "0, UTC, default now"
        datetime2 UpdatedAt "0, UTC, default now"
    }
```

The number at the start of a note is the column's length or precision. Columns are `NOT NULL` unless marked nullable. Every `PK` is an `IDENTITY` column.

**Dates and times:**

| Columns | Type | Meaning |
|---|---|---|
| `CreatedAt`, `UpdatedAt` | `datetime2` | An exact moment, in UTC |
| `ServiceDate`, `SubmittedDate`, `DeniedDate`, `AppealDeadline`, `AppealDate`, `DateOfBirth` | `date` | A calendar day with no time zone, saved as entered or calculated |

Checks against "today", such as whether an appeal deadline has passed, use the current date in the billing team's time zone (India), not the server's date or the UTC date. The time zone is an application setting, so these rules are checked in code, not by CHECK constraints.

**Sequence:** `dbo.ClaimNumberSequence` supplies `Claims.ClaimNumber` (see D2).

## Relationships

| Parent | Child | Cardinality | On delete |
|---|---|---|---|
| Payers | Patients | 1 : many | No action |
| Payers | Claims | 1 : many | No action |
| Patients | Claims | 1 : many | No action |
| Users | Claims (assigned to) | 1 : many, optional | No action |
| Claims | Denials | 1 : many | No action |
| Users | Denials (created by) | 1 : many | No action |
| Denials | Appeals | 1 : many | No action |
| Users | Appeals (created by) | 1 : many | No action |

## Indexes

`UX_` indexes are created by `UNIQUE` constraints on the column, except the filtered one on Appeals. `PK_` indexes are clustered and not listed.

| Table | Index | Purpose |
|---|---|---|
| Users | `UX_Users_UserName` | Login lookup |
| Payers | `UX_Payers_PayerCode`, `UX_Payers_Name` | Business keys |
| Patients | `UX_Patients_Mrn`, `IX_Patients_PayerId` | Business key, FK join |
| Claims | `UX_Claims_ClaimNumber` | Business key |
| Claims | `IX_Claims_PatientId`, `IX_Claims_PayerId` | FK joins |
| Claims | `IX_Claims_AssignedToUserId_Status` (AssignedToUserId, Status) INCLUDE (SubmittedDate, BilledAmount, PaidAmount, PayerId, PatientId) | Work queue |
| Claims | `IX_Claims_Open` (PayerId, SubmittedDate) INCLUDE (BilledAmount, PaidAmount) WHERE Status IN ('Submitted','Denied','Appealed') | A/R aging (filtered index) |
| Denials | `IX_Denials_ClaimId` (ClaimId) INCLUDE (DeniedDate, AppealDeadline) | Latest denial per claim |
| Appeals | `IX_Appeals_DenialId` (DenialId) | FK join |
| Appeals | `UX_Appeals_DenialId_Pending` (DenialId) WHERE Outcome = 'Pending' | Allows one pending appeal per denial (filtered unique index) |

## Decisions

| # | Decision |
|---|---|
| D1 | Status and type columns (Claims.Status, Appeals.Outcome, Payers.PayerType, Users.Role, Patients.Gender) are stored as text with CHECK constraints, not lookup tables. |
| D2 | Claims.ClaimNumber is generated by the server when a claim is created (`CLM-` + 6 digits, next in sequence). The number comes from the SQL Server sequence `dbo.ClaimNumberSequence` through a default on the column, so two users saving together can't get the same one. Failed inserts can leave gaps. Seed claims use the same format. |
| D3 | Database-first: SQL scripts in `/db` own the schema (tables, constraints, indexes), the stored procedures and the seed data. EF Core migrations are not used. DbUp applies the scripts and records them in `dbo.SchemaVersions`. |
| D4 | The EF Core entities and DbContext are scaffolded from the database once, then maintained by hand. A schema change adds a script in `/db/04-changes` and updates the matching entity together. |
| D5 | A denial can be appealed more than once, so appeals have their own table. Only one appeal per denial can be Pending (enforced by `UX_Appeals_DenialId_Pending`). Every appeal must be filed by the denial's original AppealDeadline, and losing an appeal doesn't extend it (checked in `ClaimTrack.Services`, because it compares two tables). |
