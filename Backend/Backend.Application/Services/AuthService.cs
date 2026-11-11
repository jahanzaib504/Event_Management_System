using Backend.Application.Dtos.Auth;
using Backend.Application.Dtos.User;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces;
using Backend.Domain.Models;
using Backend.Infrastructure.Data;
using Backend.Infrastructure.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Services;

public sealed class AuthService(
    IUserRepository userRepository,
    AppDbContext dbContext,
    IPasswordHasher<User> passwordHasher,
    ITokenService tokenService) : IAuthService
{
    public async Task<AuthResponseDto> RegisterUserAsync(
        AuthRegisterRequestDto request,
        CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        if (await userRepository.Exists(email, cancellationToken))
            throw new ConflictException("An account with this email already exists.");

        var attendeeRole = await dbContext.Roles
            .SingleOrDefaultAsync(role => role.Name == "Attendee" && role.IsActive && !role.IsDeleted, cancellationToken);
        if (attendeeRole is null)
            throw new InvalidOperationException("The Attendee role is not configured.");

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            Phone = request.Phone?.Trim(),
            RoleId = attendeeRole.Id,
            Role = attendeeRole,
            IsActive = true,
            IsDeleted = false
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        user = await userRepository.CreateAsync(user, cancellationToken);
        return CreateAuthResponse(user);
    }

    public async Task<AuthResponseDto> LoginAsync(
        AuthLoginRequestDto request,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByEmailAsync(request.Email.Trim(), cancellationToken);
        if (user is null || user.IsDeleted || !user.IsActive ||
            user.Role is null || user.Role.IsDeleted || !user.Role.IsActive ||
            passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            throw new UnauthorizedException("Email or password is incorrect.");

        return CreateAuthResponse(user);
    }

    private AuthResponseDto CreateAuthResponse(User user)
    {
        var (token, expiresAt) = tokenService.CreateToken(user);
        var role = user.Role?.Name ?? "Attendee";
        var profile = new UserResponseDto(
            user.Id,
            user.FullName,
            user.Email,
            user.Phone,
            role,
            ToUtcOffset(user.CreatedAt));
        return new AuthResponseDto(token, new DateTimeOffset(DateTime.SpecifyKind(expiresAt, DateTimeKind.Utc)), profile);
    }

    private static DateTimeOffset ToUtcOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
