using Backend.Application.Dtos.User;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Services;

public sealed class UserService(AppDbContext dbContext) : IUserService
{
    public async Task<UserResponseDto> GetByIdAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await dbContext.Users
            .Include(item => item.Role)
            .SingleOrDefaultAsync(item => item.Id == userId && !item.IsDeleted && item.IsActive, cancellationToken)
            ?? throw new NotFoundException("User was not found.");
        return ToResponse(user);
    }

    public async Task<IReadOnlyList<UserResponseDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var users = await dbContext.Users
            .Include(item => item.Role)
            .Where(item => !item.IsDeleted)
            .OrderBy(item => item.Id)
            .ToListAsync(cancellationToken);
        return users.Select(ToResponse).ToArray();
    }

    public async Task<UserResponseDto> UpdateProfileAsync(
        int userId,
        UpdateUserProfileRequest request,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users
            .Include(item => item.Role)
            .SingleOrDefaultAsync(item => item.Id == userId && !item.IsDeleted && item.IsActive, cancellationToken)
            ?? throw new NotFoundException("User was not found.");
        user.FullName = request.FullName.Trim();
        user.Phone = request.Phone?.Trim();
        user.UpdatedAt = DateTime.UtcNow;
        user.UpdatedBy = userId;
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToResponse(user);
    }

    public async Task<UserResponseDto> UpdateRoleAsync(
        int userId,
        string roleName,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users
            .Include(item => item.Role)
            .SingleOrDefaultAsync(item => item.Id == userId && !item.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("User was not found.");
        var role = await dbContext.Roles.SingleOrDefaultAsync(
            item => item.Name == roleName && item.IsActive && !item.IsDeleted,
            cancellationToken) ?? throw new NotFoundException("Role was not found.");
        user.RoleId = role.Id;
        user.Role = role;
        user.UpdatedAt = DateTime.UtcNow;
        user.UpdatedBy = userId;
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToResponse(user);
    }

    private static UserResponseDto ToResponse(Backend.Domain.Models.User user) =>
        new(user.Id, user.FullName, user.Email, user.Phone, user.Role?.Name ?? "Attendee",
            new DateTimeOffset(DateTime.SpecifyKind(user.CreatedAt, DateTimeKind.Utc)));
}
