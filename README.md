# ClaimTrack — Claims & Denials Tracker

ClaimTrack is a proof-of-concept application for tracking medical claims, payer denials and accounts receivable. Billers work a queue of claims and update their status. Supervisors manage payers, review denial trends and export reports.

> **Status:** Planning. Details will be added as the project takes shape.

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
frontend/claimtrack-ui/   Angular 22 app
db/                       SQL Server scripts (tables, seed data, stored procedures)
docs/                     Requirements and design documents
```

## Getting started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (8.0.4xx; pinned in `backend/global.json`)
- [Node.js 24](https://nodejs.org/) (24.15 or later; see `frontend/claimtrack-ui/.nvmrc`)
- SQL Server LocalDB 2022 or later (installed with Visual Studio or SQL Server Express)

### Run the backend

```powershell
cd backend
dotnet restore
dotnet run --project src/ClaimTrack.Web --launch-profile https
```

The app runs at https://localhost:7197 (http://localhost:5088). If your browser warns about the certificate, run `dotnet dev-certs https --trust` once.

The development connection string in `src/ClaimTrack.Web/appsettings.Development.json` points to LocalDB (`(localdb)\MSSQLLocalDB`, database `ClaimTrack`). Create the database with the scripts in `db/`; the steps are in [db/README.md](db/README.md).

### Run the frontend

```powershell
cd frontend/claimtrack-ui
npm install
npm start
```

The app runs at http://localhost:4200.

### Run the tests

```powershell
cd backend
dotnet test
```

```powershell
cd frontend/claimtrack-ui
npm test -- --watch=false
```

## Documentation

Technical specification and test plan will live in [`/docs`](docs/).
