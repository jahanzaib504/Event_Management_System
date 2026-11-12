using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Dtos.Auth;

public sealed record AuthRegisterRequestDto
{
    [Required, StringLength(100, MinimumLength = 1)]
    public required string FullName { get; init; }

    [Required, EmailAddress, StringLength(150)]
    public required string Email { get; init; }

    [Required, MinLength(8), StringLength(128)]
    public required string Password { get; init; }

    [StringLength(20)]
    public string? Phone { get; init; }
}
