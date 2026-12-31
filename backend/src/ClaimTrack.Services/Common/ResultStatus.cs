namespace ClaimTrack.Services.Common;

/// <summary>What happened when a service carried out an operation.</summary>
public enum ResultStatus
{
    /// <summary>The operation was completed.</summary>
    Success,

    /// <summary>The record does not exist.</summary>
    NotFound,

    /// <summary>Another record already has this value.</summary>
    Duplicate,

    /// <summary>The record cannot be deleted because other records refer to it.</summary>
    InUse,

    /// <summary>Another user has changed the record since it was opened.</summary>
    ConcurrencyConflict,

    /// <summary>A field refers to something that does not exist or cannot be used.</summary>
    Invalid,

    /// <summary>The claim is past the Submitted status, so it can no longer be edited or deleted.</summary>
    NotSubmitted,
}
