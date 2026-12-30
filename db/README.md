# Database scripts

These SQL Server scripts own the ClaimTrack schema. EF Core maps to it and doesn't use migrations. A small console app, `backend/src/ClaimTrack.DbMigrator`, applies them with [DbUp](https://dbup.readthedocs.io/).

| Path, in the order it runs | Contents | Runs |
|---|---|---|
| `01-tables/<NN>-<TableName>.sql` | The starting tables, one file each, with their constraints and indexes | Once per database |
| `02-seed/<NN>-<TableName>.sql` | Synthetic users, payers, patients and claims | Once per database |
| `04-changes/<NNN>-<what-changes>.sql` | Every change to the tables or data since | Once per database |
| `03-procs/<NN>-<ProcName>.sql` | One file per stored procedure | Every time |

The procedures run last because they can use changed tables.

## Create or update the database

Needs SQL Server 2022 or later, because the seed scripts use `GENERATE_SERIES`. Run from the `backend/` folder:

```powershell
dotnet run --project src/ClaimTrack.DbMigrator -- ../db
```

This creates the database if it is missing. Otherwise it applies only the scripts the database hasn't had yet and keeps the data. The table `dbo.SchemaVersions` records which scripts have run. A database built before DbUp was added is recognized, and its table and seed scripts are recorded as already run.

The app uses LocalDB unless the environment variable `ConnectionStrings__ClaimTrack` is set. Docker Compose runs it on every start.

## Change the schema

1. Add the next script in `04-changes/`, for example `001-add-claims-priority.sql`. Use three digits, because the scripts run in name order.
2. Update the matching EF Core entity and the [ER diagram](../docs/db/er-diagram.md).
3. Edit any affected stored procedure in place in `03-procs/`. Keep `CREATE OR ALTER`.
4. Run the command above.

- **Don't edit or rename a table, seed or change script once it is merged.** Databases that already ran it won't run it again. Fix a mistake with a new script.
- Each script runs in a transaction. If one fails, it is rolled back and the later scripts don't run. Fix it and run the command again.
- To remove a stored procedure, delete its file and drop it in a change script.

## Seed data

3 users, 8 payers, 150 patients and 500 claims. Claims are Submitted or Paid; denials and appeals are created in the app. Submitted dates cover the 12 months before the day the database is created, so rebuild before a demo to keep the reports current.

The demo sign-ins are in `02-seed/01-Users.sql`. They are for local development only.

## Rebuild

To start again with new seed dates, drop the database and run the command above. **This deletes all its data:**

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -Q "DROP DATABASE IF EXISTS ClaimTrack"
```

See [docs/db/er-diagram.md](../docs/db/er-diagram.md) for the schema design.
