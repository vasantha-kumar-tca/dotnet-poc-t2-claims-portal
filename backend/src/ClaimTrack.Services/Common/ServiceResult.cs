namespace ClaimTrack.Services.Common;

/// <summary>The outcome of a service operation.</summary>
/// <param name="Status">What happened.</param>
/// <param name="Message">What to tell the user when the operation was refused.</param>
/// <param name="Field">The request property at fault, if the problem is with one field.</param>
public record ServiceResult(ResultStatus Status, string? Message = null, string? Field = null);

/// <summary>The outcome of a service operation that returns a value.</summary>
/// <typeparam name="T">The type of value returned.</typeparam>
/// <param name="Status">What happened.</param>
/// <param name="Value">The result, set only on success.</param>
/// <param name="Message">What to tell the user when the operation was refused.</param>
/// <param name="Field">The request property at fault, if the problem is with one field.</param>
public record ServiceResult<T>(ResultStatus Status, T? Value = default, string? Message = null, string? Field = null)
    : ServiceResult(Status, Message, Field);
