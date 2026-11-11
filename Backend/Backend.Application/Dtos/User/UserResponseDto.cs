namespace Backend.Application.Dtos.User;

/// <summary>Public user profile; never includes password or credential data.</summary>
public sealed record UserResponseDto(
    int Id,
    string FullName,
    string Email,
    string? Phone,
    string Role,
    DateTimeOffset CreatedAt);

/// <summary>Fields a user may change on their own profile.</summary>
public sealed record UpdateUserProfileRequest
{
    /// <summary>Display name.</summary>
    public required string FullName { get; init; }

    /// <summary>Optional phone number.</summary>
    public string? Phone { get; init; }
}

/// <summary>Administrator request to assign an existing role.</summary>
public sealed record UpdateUserRoleRequest
{
    /// <summary>Name of an existing role: Admin, Organizer, or Attendee.</summary>
    public required string Role { get; init; }
}
