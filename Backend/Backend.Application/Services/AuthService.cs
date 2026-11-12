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
        
        var user = new User
        {
            FullName = dto.FullName.Trim(),
            Email = email,
            Phone = dto.Phone?.Trim(),
            IsActive = true, 
            IsDeleted = false
        };
        user.PasswordHash = passwordHasher.HashPassword(user, dto.Password);
        user = await userRepository.CreateAsync(user, cancellationToken);
        return await CreateAuthResponse(user);
    }

    public async Task<AuthResponseDto> LoginAsync(
        AuthLoginRequestDto dto,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByEmailAsync(dto.Email.Trim(), cancellationToken);
        if(user == null)
            throw new ConflictException("Incorrect email or password");

        var isPasswordMatch = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password) == PasswordVerificationResult.Success;

        if(!isPasswordMatch)
            throw new ConflictException("Incorrect email or password");

        return await CreateAuthResponse(user);
    }

    private async Task<AuthResponseDto> CreateAuthResponse(User user)
    {
        var (token, expiresAt, refreshToken, permissions) = await tokenService.CreateToken(user);
        var profile = new UserResponseDto(
            user.Id,
            user.FullName,
            user.Email,
            user.Phone,
            ToUtcOffset(user.CreatedAt));

        return new AuthResponseDto(token, new DateTimeOffset(DateTime.SpecifyKind(expiresAt, DateTimeKind.Utc)), refreshToken, permissions, profile);
    }

    private static DateTimeOffset ToUtcOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
