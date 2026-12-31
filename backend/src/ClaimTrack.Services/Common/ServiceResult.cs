namespace ClaimTrack.Services.Common;

/// <summary>The outcome of a service operation.</summary>
/// <param name="Status">What happened.</param>
/// <param name="Message">What to tell the user when the operation was refused.</param>
/// <param name="FieldErrors">The request properties at fault, if the problem is with particular fields.</param>
public record ServiceResult(ResultStatus Status, string? Message = null, IReadOnlyList<FieldError>? FieldErrors = null);

/// <summary>The outcome of a service operation that returns a value.</summary>
/// <typeparam name="T">The type of value returned.</typeparam>
/// <param name="Status">What happened.</param>
/// <param name="Value">The result, set only on success.</param>
/// <param name="Message">What to tell the user when the operation was refused.</param>
/// <param name="FieldErrors">The request properties at fault, if the problem is with particular fields.</param>
public record ServiceResult<T>(ResultStatus Status, T? Value = default, string? Message = null, IReadOnlyList<FieldError>? FieldErrors = null)
    : ServiceResult(Status, Message, FieldErrors);

/// <summary>A problem with one field of a request.</summary>
/// <param name="Field">The request property at fault.</param>
/// <param name="Message">What to tell the user.</param>
public record FieldError(string Field, string Message);
