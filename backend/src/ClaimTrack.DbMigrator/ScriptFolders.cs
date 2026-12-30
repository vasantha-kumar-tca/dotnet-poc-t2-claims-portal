using DbUp.Engine;
using DbUp.Support;

namespace ClaimTrack.DbMigrator;

/// <summary>Reads the scripts in the db folder and sets when each one runs.</summary>
internal static class ScriptFolders
{
    /// <summary>The starting tables and seed data. Each script runs once per database.</summary>
    public static List<SqlScript> LoadBaseline(string dbFolder) =>
        [.. Load(dbFolder, "01-tables", ScriptType.RunOnce, 1), .. Load(dbFolder, "02-seed", ScriptType.RunOnce, 2)];

    /// <summary>The changes made since. Each script runs once per database.</summary>
    public static List<SqlScript> LoadChanges(string dbFolder) => Load(dbFolder, "04-changes", ScriptType.RunOnce, 3);

    /// <summary>The stored procedures. They run every time, and last, because they can use changed tables.</summary>
    public static List<SqlScript> LoadProcedures(string dbFolder) => Load(dbFolder, "03-procs", ScriptType.RunAlways, 4);

    // The script name goes in the history table. It uses "/" on every system, so Windows and Linux agree.
    private static List<SqlScript> Load(string dbFolder, string folder, ScriptType type, int group) =>
        Directory.GetFiles(Path.Combine(dbFolder, folder), "*.sql")
            .Select(path => new SqlScript(
                $"{folder}/{Path.GetFileName(path)}",
                File.ReadAllText(path),
                new SqlScriptOptions { ScriptType = type, RunGroupOrder = group }))
            .ToList();
}
