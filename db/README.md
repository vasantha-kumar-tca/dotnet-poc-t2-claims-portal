# Database scripts

These SQL Server scripts own the ClaimTrack schema. EF Core maps to it and doesn't use migrations.

| Path | Contents |
|---|---|
| `run-all.sql` | Creates the `ClaimTrack` database and runs the scripts in dependency order |
| `01-tables/00-ClaimNumberSequence.sql` | Sequence that supplies the next claim number |
| `01-tables/<NN>-<TableName>.sql` | One file per table, with its constraints and indexes. `NN` is the execution order |
| `02-seed/<NN>-<TableName>.sql` | Synthetic users, payers, patients and claims, in the same order |
| `03-procs/<NN>-<ProcName>.sql` | One file per stored procedure |

## Build the database

Needs SQL Server 2022 or later, because the seed scripts use `GENERATE_SERIES`. Run from the `db/` folder:

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i run-all.sql
```

## Seed data

3 users, 8 payers, 150 patients and 500 claims. Claims are Submitted or Paid; denials and appeals are created in the app. Submitted dates cover the 12 months before the day you run it, so rebuild before a demo to keep the reports current.

The demo sign-ins are in `02-seed/01-Users.sql`. They are for local development only.

## Rebuild

The scripts create tables and don't alter existing ones, so they need an empty database. To rebuild after a script change, drop the database first. **This deletes all its data:**

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -Q "DROP DATABASE IF EXISTS ClaimTrack"
```

See [docs/db/er-diagram.md](../docs/db/er-diagram.md) for the schema design.
