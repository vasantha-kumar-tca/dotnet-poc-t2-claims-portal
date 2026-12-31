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
  src/ClaimTrack.DbMigrator/ Applies the db/ scripts to a database (DbUp)
  tests/                    xUnit unit and integration tests
db/                       SQL Server scripts (tables, seed data, stored procedures, changes)
docs/                     Requirements and design documents
```

The Angular app will be added in `frontend/claimtrack-ui/` in week 3 of the [release plan](docs/requirements/functional-prd.md#9-release-plan).

## Getting started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (8.0.4xx; pinned in `backend/global.json`)
- SQL Server LocalDB 2022 or later. Visual Studio may install an older version, so check it as shown below

Check the LocalDB version:

```powershell
sqllocaldb info MSSQLLocalDB
```

`Version` must be 16 or higher (16 is SQL Server 2022). The seed scripts fail on older versions.

### Create the database

From the repository root:

```powershell
cd backend
dotnet run --project src/ClaimTrack.DbMigrator -- ../db
```

This creates the `ClaimTrack` database with its seed data. Run it again after pulling changes to `db/`: it applies only what your database hasn't had yet and keeps the data. See [db/README.md](db/README.md) for how to change the schema.

### Run the backend

From the repository root:

```powershell
cd backend
dotnet restore
dotnet run --project src/ClaimTrack.Web --launch-profile https
```

The app runs at https://localhost:7197 (http://localhost:5088). If your browser warns about the certificate, run `dotnet dev-certs https --trust` once.

The development connection string in `src/ClaimTrack.Web/appsettings.Development.json` points to LocalDB (`(localdb)\MSSQLLocalDB`, database `ClaimTrack`).

### Run with Docker instead

This runs the API and a SQL Server 2022 container together, without the .NET SDK or LocalDB. It needs [Docker Desktop](https://www.docker.com/products/docker-desktop/) with Linux containers.

From the repository root, copy the settings file, then set `MSSQL_SA_PASSWORD` in `.env`:

```powershell
Copy-Item .env.example .env
```

Build and start everything:

```powershell
docker compose up --build
```

The first start creates the database with its seed data. Later starts apply any new scripts in `db/` and keep the data. The API then runs at http://localhost:8080/swagger. This database is separate from the LocalDB one.

Stop the containers and keep the data:

```powershell
docker compose down
```

To start again with a new database or to change the password, remove its volume and start again. **This deletes all the container database's data:**

```powershell
docker compose down --volumes
```

### Run the tests

From the repository root:

```powershell
cd backend
dotnet test
```

## Documentation

- [Functional PRD](docs/requirements/functional-prd.md)
- [Database ER diagram](docs/db/er-diagram.md)
- [Reviews](docs/reviews/): findings from each review and how they were resolved, one file per review, named by date

The technical specification and test plan will also live in [`docs/`](docs/).
