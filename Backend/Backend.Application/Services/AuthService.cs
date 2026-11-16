using Backend.Application.Dtos.Auth;
using Backend.Application.Dtos.User;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces;
using Backend.Domain.Models;
using Backend.Infrastructure.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace Backend.Application.Services;

public sealed class AuthService(
    IUserRepository userRepository,
    IPasswordHasher<User> passwordHasher,
    ITokenService tokenService) : IAuthService
{
    public async Task<AuthResponseDto> RegisterUserAsync(
        AuthRegisterRequestDto dto,
        CancellationToken cancellationToken)
    {
        var email = dto.Email.Trim();
        if (await userRepository.Exists(email, cancellationToken))
            throw new ConflictException("An account with this email already exists.");

        // New users are assinged attendee role by default
        var attendeeRole = await userRepository.GetRoleByNameAsync("Attendee", cancellationToken)
            ?? throw new InvalidOperationException("The Attendee role is not configured.");
        var user = new User
        {
            FullName = dto.FullName.Trim(),
            Email = email,
            Phone = dto.Phone?.Trim(),
            IsActive = true,
            IsDeleted = false,
            UserRoles =
            {
                new UserRole
                {
                    RoleId = attendeeRole.Id,
                    Role = attendeeRole,
                    AssignedAt = DateTime.UtcNow,
                    
                }
            }
        };
        user.PasswordHash = passwordHasher.HashPassword(user, dto.Password);
        user = await userRepository.CreateAsync(user, cancellationToken);
        return await CreateAuthResponse(user, cancellationToken);
    }

    public async Task<AuthResponseDto> LoginAsync(
        AuthLoginRequestDto dto,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByEmailAsync(dto.Email.Trim(), cancellationToken);
        if (user is null || user.IsDeleted || !user.IsActive)
            throw new UnauthorizedException("Incorrect email or password.");

        var isPasswordMatch = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password) == PasswordVerificationResult.Success;

        if (!isPasswordMatch)
            throw new UnauthorizedException("Incorrect email or password.");

        return await CreateAuthResponse(user, cancellationToken);
    }

    private async Task<AuthResponseDto> CreateAuthResponse(User user, CancellationToken cancellationToken)
    {
        var (token, expiresAt, refreshToken, permissions) =
            await tokenService.CreateToken(user, cancellationToken);
        var profile = new UserResponseDto(
            user.Id,
            user.FullName,
            user.Email,
            user.Phone,
            ToUtcOffset(user.CreatedAt),
            user.UserRoles
                .Where(userRole => userRole.Role.IsActive && !userRole.Role.IsDeleted)
                .Select(userRole => userRole.Role.Name)
                .OrderBy(name => name)
                .ToArray());

        return new AuthResponseDto(token, new DateTimeOffset(DateTime.SpecifyKind(expiresAt, DateTimeKind.Utc)), refreshToken, permissions, profile);
    }

    private static DateTimeOffset ToUtcOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
