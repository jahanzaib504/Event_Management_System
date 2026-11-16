using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Dtos.User;

public sealed record UserResponseDto(
    int Id,
    string FullName,
    string Email,
    string? Phone,
    DateTimeOffset CreatedAt,
    IReadOnlyList<string> Roles);

public sealed record UpdateUserProfileRequest
{
    [Required, StringLength(100, MinimumLength = 1)]
    public required string FullName { get; init; }

    [StringLength(20)]
    public string? Phone { get; init; }
}

public sealed record UpdateUserRoleRequest
{
    [Required, StringLength(50, MinimumLength = 1)]
    public required string Role { get; init; }
}
