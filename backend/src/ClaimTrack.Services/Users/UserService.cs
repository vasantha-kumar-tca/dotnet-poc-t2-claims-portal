using ClaimTrack.Contracts.Users.Responses;
using ClaimTrack.Data;

using Microsoft.EntityFrameworkCore;

namespace ClaimTrack.Services.Users;

/// <summary>Reads users from the database with EF Core.</summary>
public class UserService : IUserService
{
    private readonly ClaimTrackContext _dbContext;

    public UserService(ClaimTrackContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<UserListItem>> GetUsersAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Users
            .AsNoTracking()
            .Where(u => u.IsActive)
            .OrderBy(u => u.DisplayName)
            .ThenBy(u => u.UserId)
            .Select(u => new UserListItem
            {
                Id = u.UserId,
                DisplayName = u.DisplayName
            })
            .ToListAsync(cancellationToken);
    }
}
