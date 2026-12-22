# CLAUDE.md

Guidance for Claude Code (and other AI assistants) working in this repository.

## Project

ClaimTrack is a 4-week proof of concept for tracking medical claims, payer denials and accounts receivable. Its main goal is to cover each topic in the training plan with the smallest feature that demonstrates it. Breadth of functionality is not the goal.

- Requirements: [docs/requirements/functional-requirements.md](docs/requirements/functional-requirements.md)
- Database design: [docs/db/er-diagram.md](docs/db/er-diagram.md)
- Run steps: [README.md](README.md)

## Stack and versions

| Area | Technology | Version |
|---|---|---|
| Backend | ASP.NET Core (MVC + Web API), C# | .NET 8 (`net8.0`), SDK pinned in `backend/global.json` |
| Data | SQL Server (LocalDB for development), EF Core, Dapper | EF Core 8.x |
| Frontend | Angular, DevExtreme, Chart.js | Angular 22, Node 24 (`.nvmrc`) |
| MVC client | jQuery, DevExtreme, Bootstrap | served from `wwwroot/lib` |
| Tests | xUnit (backend), Vitest (Angular) | |

Use only package versions that support `net8.0`. Don't upgrade the target framework or Angular major version.

## Repository layout

```
backend/                        .NET 8 solution: ClaimTrack.sln
  src/ClaimTrack.Web/             ASP.NET Core host: API controllers, MVC controllers + Razor views, wwwroot
  src/ClaimTrack.Core/            Entities, enums (e.g. ClaimStatus), business rules, interfaces; no data access
  src/ClaimTrack.Data/            EF Core DbContext, Dapper queries / stored procedure calls
  tests/ClaimTrack.UnitTests/     xUnit tests for Core logic
  tests/ClaimTrack.IntegrationTests/  xUnit tests against the Web host
frontend/claimtrack-ui/         Angular app: work queue, claim detail, denials/appeals, login, reports
db/                             SQL Server scripts: tables, seed data, stored procedures
docs/                           Requirements, DB design, later tech-spec.md and test-plan.md
```

Where code goes:
- Server-rendered screens (payer admin, DevExtreme claims grid, jQuery AJAX status update) live in `ClaimTrack.Web` (MVC). They are not in `frontend/`.
- `frontend/` holds only the Angular app. It talks to the backend through the Web API.
- Project references flow one way: Web → Core and Data; Data → Core. Core references nothing.

## Commands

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

### Git and PRs
- `main` is protected. Work on a feature branch, one per week's scope, and merge through a pull request.
- Commit messages follow [Conventional Commits](https://www.conventionalcommits.org/) (`feat:`, `fix:`, `docs:`, `test:`, `chore:`, `refactor:`).
- Every PR uses [.github/pull_request_template.md](.github/pull_request_template.md). It lists the requirement IDs covered (F1–F8), run and verify steps, screenshots, and the AI-assisted parts. Each PR needs one peer review.
- The README run steps must work from a clean clone at every demo.

### Code
- C# style follows [.editorconfig](.editorconfig). The Angular app has its own `.editorconfig` and `.prettierrc`.
- Build with no warnings. New logic needs tests.
- Enforce role restrictions (Biller and Supervisor) on the server. Hiding them in the UI is not enough.
- Claim status changes follow the transition rules in the requirements doc (§3). Keep that logic in `ClaimTrack.Core`.

### Database
- Database-first: the SQL scripts in `db/` own the schema. Don't add EF Core migrations or call `EnsureCreated`.
- Schema changes go in a `db/` script, never a manual step. Update the matching EF Core entity and mapping in the same change.
- The entities and DbContext are scaffolded from the database once, then maintained by hand. Don't re-scaffold over them.
- Development uses LocalDB (`(localdb)\MSSQLLocalDB`, database `ClaimTrack`).

### Data and secrets
- All data is synthetic. Never commit real patient data.
- Never commit secrets: use `dotnet user-secrets` or environment variables. The LocalDB connection string uses Windows auth and holds no secret.

## Working with Claude

- **Discuss before writing.** For design or requirements work, raise the options and a recommendation in chat and wait for a decision before you create or change files.
- **Stay in scope.** Build only what the requirements and the current week's plan ask for. Don't add features, tables, roles or endpoints without explicit approval.
- **Commits.** Stage only the files the user has approved. Never `git add -A`. Don't add Claude co-author or attribution lines to commits or PRs.
- **Never push.** Pushing and merging are left to the user.
- **Say what was AI-assisted.** When preparing a PR, list which parts were AI-assisted so the author can fill in the PR template's AI-assisted section.
- **Verify before claiming done.** Run `dotnet build` / `dotnet test` and `npm test` for the parts you changed, and report failures as they are.
