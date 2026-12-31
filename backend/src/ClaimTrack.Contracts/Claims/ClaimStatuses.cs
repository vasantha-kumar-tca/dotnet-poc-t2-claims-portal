namespace ClaimTrack.Contracts.Claims;

/// <summary>The claim status values, as stored in the database.</summary>
/// <remarks>
/// SQL can't use these constants. When a status changes, also update CK_Claims_Status and IX_Claims_Open in the
/// Claims table script, the IX_Claims_Open filter in ClaimTrackContext, and the work queue and A/R aging procedures.
/// </remarks>
public static class ClaimStatuses
{
    /// <summary>Sent to the payer, awaiting a decision.</summary>
    public const string Submitted = "Submitted";

    /// <summary>The payer refused payment.</summary>
    public const string Denied = "Denied";

    /// <summary>An appeal against the denial has been filed.</summary>
    public const string Appealed = "Appealed";

    /// <summary>Payment received. Final.</summary>
    public const string Paid = "Paid";

    /// <summary>Balance closed as uncollectable. Final.</summary>
    public const string WrittenOff = "WrittenOff";

    /// <summary>Every status.</summary>
    public static IReadOnlyList<string> All { get; } = [Submitted, Denied, Appealed, Paid, WrittenOff];
}
