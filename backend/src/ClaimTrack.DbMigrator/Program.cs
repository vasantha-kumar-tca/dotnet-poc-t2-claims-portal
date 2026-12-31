using ClaimTrack.DbMigrator;

using DbUp;
using DbUp.Builder;
using DbUp.Engine;

using Microsoft.Data.SqlClient;

// Usage: dotnet run --project src/ClaimTrack.DbMigrator -- <path to the db folder>
if (args.Length != 1)
{
    Console.Error.WriteLine("Pass the path to the db folder.");
    return 1;
}

// Uses the same setting name as the API, so the two can share a value. The default is LocalDB.
var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__ClaimTrack")
    ?? @"Server=(localdb)\MSSQLLocalDB;Database=ClaimTrack;Trusted_Connection=True;TrustServerCertificate=True";

var baseline = ScriptFolders.LoadBaseline(args[0]);
var changes = ScriptFolders.LoadChanges(args[0]);
var procedures = ScriptFolders.LoadProcedures(args[0]);

EnsureDatabase.For.SqlDatabase(connectionString);

// A database built before DbUp was added already has the tables and seed data but no history.
// Record those scripts as run, so only the later changes are applied.
if (WasBuiltWithoutHistory(connectionString))
{
    Console.WriteLine("Existing database without a history: recording the table and seed scripts as already run.");
    var marked = BuildEngine(baseline).MarkAsExecuted();
    if (!marked.Successful)
    {
        return 1;
    }
}

var result = BuildEngine([.. baseline, .. changes, .. procedures]).PerformUpgrade();
return result.Successful ? 0 : 1;

UpgradeEngine BuildEngine(IEnumerable<SqlScript> scripts)
{
    UpgradeEngineBuilder builder = DeployChanges.To.SqlDatabase(connectionString)
        .WithScripts(scripts)
        .JournalToSqlTable("dbo", "SchemaVersions")
        .WithTransactionPerScript()
        .WithVariablesDisabled()
        .LogToConsole();

    return builder.Build();
}

// Looks for the last object the old build script created, so a half-built database isn't taken for a complete one.
static bool WasBuiltWithoutHistory(string connectionString)
{
    using var connection = new SqlConnection(connectionString);
    connection.Open();

    using var command = connection.CreateCommand();
    command.CommandText = """
        SELECT CASE WHEN OBJECT_ID(N'dbo.SchemaVersions') IS NULL
                     AND OBJECT_ID(N'dbo.usp_Report_ArAging') IS NOT NULL
               THEN 1 ELSE 0 END
        """;
    return (int)command.ExecuteScalar()! == 1;
}
