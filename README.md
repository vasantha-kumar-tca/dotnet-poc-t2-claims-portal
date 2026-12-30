# ClaimTrack — Claims & Denials Tracker

ClaimTrack is a proof-of-concept application for tracking medical claims, payer denials and accounts receivable. Billers work a queue of claims and update their status. Supervisors manage payers, review denial trends and export reports.

> **Status:** In progress. The database and the API for payers, claims and report data are in place. The screens follow in the [release plan](docs/requirements/functional-prd.md#9-release-plan).

## Features

- **Claims work queue:** billers see their claims in a list, open a claim's details and update its status.
- **Denials:** record a payer denial against a claim and file an appeal.
- **Payer admin:** list, create and edit payers.
- **Claims grid:** browse all claims page by page.
- **Reports:** denial and A/R reports with charts, exportable to Excel and PDF.
- **Sign-in and roles:** Billers and Supervisors each see only the actions their role allows.

## Technology

- **Backend:** ASP.NET Core 8 (MVC and Web API), C#, .NET 8
- **Data:** SQL Server, EF Core, Dapper
- **Frontend:** Angular 22, jQuery, DevExtreme, Chart.js

## Repository layout

```
backend/                  .NET 8 solution (ClaimTrack.sln)
  src/ClaimTrack.Web/       ASP.NET Core host: Web API and MVC screens
  src/ClaimTrack.Data/      Entities and data access (EF Core, Dapper)
  src/ClaimTrack.Contracts/ Request and response classes
  src/ClaimTrack.Services/  Application services and business rules
  tests/                    xUnit unit and integration tests
db/                       SQL Server scripts (tables, seed data, stored procedures)
docs/                     Requirements and design documents
```

The Angular app will be added in `frontend/claimtrack-ui/` in week 3 of the [release plan](docs/requirements/functional-prd.md#9-release-plan).

## Getting started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (8.0.4xx; pinned in `backend/global.json`)
- SQL Server LocalDB 2022 or later. Visual Studio may install an older version, so check it as shown below
- [sqlcmd](https://learn.microsoft.com/sql/tools/sqlcmd/sqlcmd-utility), which runs the database scripts

Check the LocalDB version:

```powershell
sqllocaldb info MSSQLLocalDB
```

`Version` must be 16 or higher (16 is SQL Server 2022). The seed scripts fail on older versions.

### Create the database

From the repository root:

```powershell
cd db
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i run-all.sql
```

This creates the `ClaimTrack` database with its seed data. To rebuild it after a script change, see [db/README.md](db/README.md).

### Run the backend

From the repository root:

```powershell
cd backend
dotnet restore
dotnet run --project src/ClaimTrack.Web --launch-profile https
```

The app runs at https://localhost:7197 (http://localhost:5088). If your browser warns about the certificate, run `dotnet dev-certs https --trust` once.

The development connection string in `src/ClaimTrack.Web/appsettings.Development.json` points to LocalDB (`(localdb)\MSSQLLocalDB`, database `ClaimTrack`).

### Run the tests

From the repository root:

```powershell
cd backend
dotnet test
```

The integration tests need LocalDB. They build a temporary database from the scripts in `db/`, named `ClaimTrackTests_` plus a random ID, and drop it at the end. They don't use the `ClaimTrack` database. To use another SQL Server 2022 or later, set the `CLAIMTRACK_TEST_SERVER` environment variable to its name.

## Documentation

- [Functional PRD](docs/requirements/functional-prd.md)
- [Database ER diagram](docs/db/er-diagram.md)
- [Reviews](docs/reviews/): findings from each review and how they were resolved, one file per review, named by date

The technical specification and test plan will also live in [`docs/`](docs/).
