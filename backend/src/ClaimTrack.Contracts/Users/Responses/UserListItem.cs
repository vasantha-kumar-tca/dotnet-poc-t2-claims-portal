namespace ClaimTrack.Contracts.Users.Responses;

/// <summary>A user that a claim can be assigned to.</summary>
public record UserListItem
{
    /// <summary>The user's id.</summary>
    public int Id { get; init; }

    /// <summary>The name to show for the user.</summary>
    public string DisplayName { get; init; } = string.Empty;
}
