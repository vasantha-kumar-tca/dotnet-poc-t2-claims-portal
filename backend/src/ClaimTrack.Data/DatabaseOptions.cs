namespace ClaimTrack.Data;

/// <summary>Settings for connecting to the ClaimTrack database.</summary>
public class DatabaseOptions
{
    /// <summary>The database connection string, the same one EF Core uses.</summary>
    public string ConnectionString { get; set; } = string.Empty;
}
