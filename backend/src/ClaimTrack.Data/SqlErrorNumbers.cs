namespace ClaimTrack.Data;

/// <summary>SQL Server error numbers (SqlException.Number) that services turn into results.</summary>
public static class SqlErrorNumbers
{
    /// <summary>The value already exists in a column with a unique index.</summary>
    public const int DuplicateInUniqueIndex = 2601;

    /// <summary>The value already exists in a column with a UNIQUE or PRIMARY KEY constraint.</summary>
    public const int DuplicateInUniqueConstraint = 2627;

    /// <summary>
    /// A foreign key was broken. On delete, other rows still refer to this one.
    /// SQL Server also uses this number for CHECK constraints.
    /// </summary>
    public const int ForeignKeyViolation = 547;
}
