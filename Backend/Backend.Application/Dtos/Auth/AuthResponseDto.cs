using Backend.Application.Dtos.User;
using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Dtos.Auth;

/// <summary>Authentication token and profile returned after registration or login.</summary>
public sealed record AuthResponseDto(
    string Token,
    DateTimeOffset ExpiresAt,
    string RefreshToken,
    List<string> permissions,
    UserResponseDto User);

/// <summary>Credentials used to authenticate an existing account.</summary>
public sealed record AuthLoginRequestDto
{
    /// <summary>Email address associated with the account.</summary>
    [Required, EmailAddress, StringLength(150)]
    public required string Email { get; init; }

    /// <summary>Account password.</summary>
    [Required, StringLength(128)]
    public required string Password { get; init; }
}
