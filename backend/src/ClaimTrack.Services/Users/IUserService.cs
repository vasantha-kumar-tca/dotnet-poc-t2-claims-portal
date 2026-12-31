using ClaimTrack.Contracts.Users.Responses;

namespace ClaimTrack.Services.Users;

/// <summary>Reads the users that claims can be assigned to.</summary>
public interface IUserService
{
    /// <summary>Lists active users in name order, for choosing who a claim is assigned to.</summary>
    /// <param name="cancellationToken">Cancels the query if the request is aborted.</param>
    /// <returns>The active users, or an empty list if there are none.</returns>
    Task<IReadOnlyList<UserListItem>> GetUsersAsync(CancellationToken cancellationToken);
}
