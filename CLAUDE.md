# CLAUDE.md

Guidance for Claude Code (and other AI assistants) working in this repository.

## Working agreement

**The developer leads.** Design and implementation direction comes from the developer. Claude supports that direction and doesn't set it.

| Work | Claude's role |
|---|---|
| Scaffolding, templates, boilerplate, config | Write it when asked |
| Brainstorming, explaining, reviewing | Contribute freely: options, trade-offs, a recommendation |
| Business rules, queries, stored procedures, API and UI logic, tests | Offer an outline or options, then wait for direction. Write only what was directed |

- **Discuss before writing.** For design or requirements work, raise the options in chat and wait for a decision before you create or change files.
- **One step at a time.** Finish what was asked, then stop. Don't start the next piece of work unprompted.
- **Stay in scope.** Build only what the requirements ask for. Don't add features, tables, roles or endpoints without explicit approval.
- **Point out problems.** If a direction conflicts with the requirements or an earlier decision, say so briefly and let the developer decide.
- **Verify before claiming done.** Build and test what changed, and report failures as they are.

## Project

ClaimTrack is a proof of concept for tracking medical claims, payer denials and accounts receivable. Each technology in the stack is shown with the smallest feature that demonstrates it. Breadth of functionality is not the goal.

- Requirements: [docs/requirements/functional-requirements.md](docs/requirements/functional-requirements.md)
- Database design and decisions: [docs/db/er-diagram.md](docs/db/er-diagram.md)
- Database scripts: [db/README.md](db/README.md)
- Run steps: [README.md](README.md)

## Stack

| Area | Technology | Version |
|---|---|---|
| Backend | ASP.NET Core (MVC + Web API), C# | .NET 8 (`net8.0`), SDK pinned in `backend/global.json` |
| Data | SQL Server (LocalDB for development), EF Core, Dapper | SQL Server 2022 or later, EF Core 8.x |
| Frontend | Angular, DevExtreme, Chart.js | Angular 22, Node 24 (`.nvmrc`) |
| MVC client | jQuery, DevExtreme, Bootstrap | served from `wwwroot/lib` |
| Tests | xUnit (backend), Vitest (Angular) | |

Use only package versions that support `net8.0`. Don't upgrade the target framework or the Angular major version.

## Repository layout

```
backend/                              .NET 8 solution: ClaimTrack.sln
  src/ClaimTrack.Web/                 ASP.NET Core host: API controllers, MVC controllers + Razor views, wwwroot
  src/ClaimTrack.Core/                Entities, enums, business rules, interfaces; no data access
  src/ClaimTrack.Data/                EF Core DbContext, Dapper queries and stored procedure calls
  tests/ClaimTrack.UnitTests/         xUnit tests for Core logic
  tests/ClaimTrack.IntegrationTests/  xUnit tests against the Web host
frontend/claimtrack-ui/               Angular app
db/                                   SQL Server scripts: tables, seed data, stored procedures
docs/                                 Requirements and design documents
```

- Project references go one way: Web → Core and Data; Data → Core. Core references nothing.
- MVC and the Web API share one host, `ClaimTrack.Web`. Server-rendered screens (payer admin, claims grid, in-place status update) live there, not in `frontend/`.
- The Angular app talks to the backend only through the Web API.

## Commands

Database (run from `db/`):

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i run-all.sql
```

Backend (run from `backend/`):

```powershell
dotnet build
dotnet test
dotnet run --project src/ClaimTrack.Web --launch-profile https   # https://localhost:7197, http://localhost:5088
```

Frontend (run from `frontend/claimtrack-ui/`):

```powershell
npm install
npm start                    # http://localhost:4200
npm test -- --watch=false
npm run build
```

## Conventions

### Database
- Database-first: the scripts in `db/` own the schema. Don't add EF Core migrations or call `EnsureCreated`.
- Schema changes go in a `db/` script, never a manual step. Update the matching EF Core entity and the ER diagram in the same change.
- The entities and DbContext are scaffolded from the database once, then maintained by hand. Don't re-scaffold over them.
- One file per object, in numbered folders. The number prefix is the execution order, and `run-all.sql` lists every file.
- Name every constraint and index: `PK_`, `FK_`, `UX_`, `CK_`, `DF_`, `IX_`. Write single-column constraints inline. Those that compare columns go at the end of the table.
- EF Core handles create, update and simple reads. Dapper calls the stored procedures.

### Code
- C# style follows [.editorconfig](.editorconfig). The Angular app has its own `.editorconfig` and `.prettierrc`.
- Build with no warnings. New logic needs tests.
- Claim status changes follow the transition rules in the requirements (section 3). Keep that logic in `ClaimTrack.Core`.
- Enforce role restrictions (Biller and Supervisor) on the server. Hiding them in the UI is not enough.

### Data and secrets
- All data is synthetic. Never commit real patient data.
- Never commit secrets: use `dotnet user-secrets` or environment variables. The LocalDB connection string uses Windows auth and holds no secret. The demo sign-ins in the seed data are for local development only.

### Git and pull requests
- `main` is protected. Work on a feature branch and merge through a pull request with one peer review.
- Commit messages follow [Conventional Commits](https://www.conventionalcommits.org/) (`feat:`, `fix:`, `docs:`, `test:`, `chore:`, `refactor:`).
- Commit only when asked, and stage only the files the developer has approved. Never `git add -A`.
- Never push or merge unless the developer explicitly asks for it.
- Don't add Claude co-author or attribution lines to commits or PRs.
- Every PR uses the [template](.github/pull_request_template.md): requirement IDs covered (F1–F9), run and verify steps, screenshots, and the AI-assisted parts. When preparing one, list what was AI-assisted.
- The README run steps must work from a clean clone.
