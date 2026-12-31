using ClaimTrack.Contracts.Users.Responses;
using ClaimTrack.Services.Users;

using Microsoft.AspNetCore.Mvc;

namespace ClaimTrack.Web.Controllers;

/// <summary>The users API.</summary>
[ApiController]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly IUserService _users;

    public UsersController(IUserService users)
    {
        _users = users;
    }

    /// <summary>Lists active users in name order, for choosing who a claim is assigned to.</summary>
    /// <response code="200">The active users.</response>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<UserListItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers(CancellationToken cancellationToken)
    {
        return Ok(await _users.GetUsersAsync(cancellationToken));
    }
}
