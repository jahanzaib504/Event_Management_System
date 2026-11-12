using Backend.Application.Dtos.User;
using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Dtos.Auth;

public sealed record AuthResponseDto(
    string Token,
    DateTimeOffset ExpiresAt,
    string RefreshToken,
    List<string> permissions,
    UserResponseDto User);

public sealed record AuthLoginRequestDto
{
    [Required, EmailAddress, StringLength(150)]
    public required string Email { get; init; }

    [Required, StringLength(128)]
    public required string Password { get; init; }
}
