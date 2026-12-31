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

- Functional PRD: [docs/requirements/functional-prd.md](docs/requirements/functional-prd.md)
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
  src/ClaimTrack.Data/                Entities, EF Core DbContext, Dapper queries and stored procedure calls
  src/ClaimTrack.Contracts/           Request and response classes, with their validation; no dependencies
  src/ClaimTrack.Services/            Application services and business rules, shared by the API and MVC controllers
  src/ClaimTrack.DbMigrator/          Console app that applies the db/ scripts with DbUp; no project references
  tests/ClaimTrack.UnitTests/         xUnit tests for Contracts and Services logic
  tests/ClaimTrack.IntegrationTests/  xUnit tests against the Web host
frontend/claimtrack-ui/               Angular app
db/                                   SQL Server scripts: tables, seed data, stored procedures, changes
docs/                                 Requirements and design documents
```

- Project references go one way: Web → Services, Contracts and Data; Services → Contracts and Data. Contracts and Data reference nothing.
- Controllers call services, not `ClaimTrackContext`. Web references Data only to register it in `Program.cs`.
- Services use `ClaimTrackContext` directly (no repository layer) and return results, not HTTP types. Controllers map results to status codes.
- MVC and the Web API share one host, `ClaimTrack.Web`. Server-rendered screens (payer admin, claims grid, in-place status update) live there, not in `frontend/`.
- The Angular app talks to the backend only through the Web API.

## Commands

Database (run from `backend/`; creates it or applies new scripts):

```powershell
dotnet run --project src/ClaimTrack.DbMigrator -- ../db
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
- Schema changes go in a new numbered script in `db/04-changes/`, never a manual step. DbUp runs each one once, so never edit or rename a script in `01-tables`, `02-seed` or `04-changes` after it is merged. Edit stored procedures in place in `03-procs`; they run every time. Update the matching EF Core entity and the ER diagram in the same change.
- The entities and DbContext are scaffolded from the database once, then maintained by hand. Don't re-scaffold over them.
- One file per object, in numbered folders. The number prefix is the execution order.
- Name every constraint and index: `PK_`, `FK_`, `UX_`, `CK_`, `DF_`, `IX_`. Write single-column constraints inline. Those that compare columns go at the end of the table.
- EF Core handles create, update and simple reads. Dapper calls the stored procedures.

### Data access

EF Core:
- Use `AsNoTracking()` for reads, and project to DTOs with `Select`. `Include` is fine when loading a single record. Never return entities from a service.
- Load related data through the projection or `Include`. Don't turn on lazy loading or query inside a loop.
- Filter, sort and page in the database, before `ToListAsync`. Paged queries need a unique final sort key.
- For updates and deletes, load the entity, set the original `RowVersion` to the client's version, then change or remove it and save. The API sends the version as `ETag` and reads it from `If-Match`. Don't use `Update()` on an entity built from a request.
- Set `UpdatedAt` in code on every update. The database default only applies on insert.
- Call `SaveChangesAsync` once per operation, so related changes succeed or fail together.
- Turn `DbUpdateConcurrencyException` and SQL errors 2601, 2627 (duplicate) and 547 (foreign key or check constraint) into service results. Let other errors through.

Dapper:
- Use it only for stored procedures, with `CommandType.StoredProcedure`. Keep these calls in `ClaimTrack.Data`.
- Always pass values as parameters. Never build SQL from strings.
- Map each result to a typed class whose property names match the procedure's columns. Don't use `dynamic`.
- Open a new `SqlConnection` per call with `await using`, using the same connection string as EF Core.

Both:
- Use async methods throughout, and pass the `CancellationToken` from the controller down.
- Use `DateOnly` for `date` columns and `decimal` for money.
- Columns ending in `At` are moments, always in UTC. Columns ending in `Date` or `Deadline`, and `DateOfBirth`, are calendar days with no time zone. Save them as entered and never convert them.
- "Today" is the date in the billing team's time zone (the `BusinessTimeZone` setting). In C#, inject `TimeProvider` and call `GetToday()`; don't use `DateTime.Today`. Pass it to stored procedures as `@BusinessDate`; don't use the database server's date.

### Code
- C# style follows [.editorconfig](.editorconfig). The Angular app has its own `.editorconfig` and `.prettierrc`.
- Build with no warnings. New logic needs tests.
- Claim status changes follow the transition rules in the functional PRD (section 4). Keep that logic in `ClaimTrack.Services`.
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
- Every PR uses the [template](.github/pull_request_template.md): requirement IDs covered (F1–F10), run and verify steps, screenshots, and the AI-assisted parts. When preparing one, list what was AI-assisted.
- The README run steps must work from a clean clone.
