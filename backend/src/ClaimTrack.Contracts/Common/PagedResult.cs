namespace ClaimTrack.Contracts.Common;

/// <summary>One page of a list.</summary>
/// <typeparam name="T">The type of item in the list.</typeparam>
/// <param name="Items">The items on this page.</param>
/// <param name="TotalCount">The number of matching items on all pages.</param>
public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount);
