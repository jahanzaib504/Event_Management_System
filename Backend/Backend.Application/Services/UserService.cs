using Backend.Application.Dtos.Role;
using Backend.Application.Dtos.User;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces;
using Backend.Infrastructure.Interfaces;
using System.ComponentModel;
namespace Backend.Application.Services;

public sealed class UserService(IUserRepository repository, IRoleRepository roleRepository) : IUserService
{
    [Description("Retrieves a user by their unique identifier.")]
    public async Task<UserResponseDto> GetByIdAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await repository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User was not found.");
        if (user.IsDeleted || !user.IsActive) throw new NotFoundException("User was not found.");
        return ToResponse(user);
    }
    [Description("Retrieves all users in the system.")]
    public async Task<IReadOnlyList<UserResponseDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var users = (await repository.GetAllAsync(cancellationToken)).OrderBy(item => item.Id).ToList();
        return users.Select(ToResponse).ToArray();
    }
    [Description("Updates the profile information of a user.")]
    public async Task<UserResponseDto> UpdateProfileAsync(
        int userId,
        UpdateUserProfileRequest request,
        CancellationToken cancellationToken)
    {
        var user = await repository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User was not found.");
        if (user.IsDeleted || !user.IsActive) throw new NotFoundException("User was not found.");
        user.FullName = request.FullName.Trim();
        user.Phone = request.Phone?.Trim();
        user.UpdatedAt = DateTime.UtcNow;
        user.UpdatedBy = userId;
        user = await repository.UpdateAsync(user, cancellationToken);
        return ToResponse(user);
    }
    // Assigns a list of roles to a user
    [Description("Assigns a list of roles to a user.")]
    public async Task<UserResponseDto> SetRolesAsync(
        int userId,
        int assignedBy,
        SetRoleRequestDto request,
        CancellationToken cancellationToken)
    {
        if (userId == assignedBy)
            throw new ForbiddenException("You cannot change the roles assigned to your own account.");

        var user = await repository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User was not found.");

        if (user.IsDeleted || !user.IsActive)
            throw new NotFoundException("User was not found.");

        if (request.Roles is null || request.Roles.Count == 0)
            throw new BadRequestException("At least one role must be provided.");

        var roleNames = request.Roles
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (roleNames.Length == 0)
            throw new BadRequestException("Role names cannot be empty.");

        var existingRoles = await roleRepository.GetByNamesAsync(
            roleNames,
            cancellationToken);

        var existingRoleNames = existingRoles
            .Select(role => role.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var invalidRoles = roleNames
            .Where(name => !existingRoleNames.Contains(name))
            .ToArray();

        if (invalidRoles.Length > 0)
            throw new NotFoundException(
                $"The following roles were not found: {string.Join(", ", invalidRoles)}.");

        if (!await repository.SetRolesAsync(
            userId,
            assignedBy,
            roleNames,
            cancellationToken))
            throw new NotFoundException("User was not found.");

        var updatedUser = await repository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User was not found.");
        return ToResponse(updatedUser);
    }
    [Description("Assigns a single role to a user.")]
    public Task<UserResponseDto> SetRoleAsync(
        int userId,
        int assignedBy,
        SetRoleRequestDto request,
        CancellationToken cancellationToken) =>
        SetRolesAsync(userId, assignedBy, request, cancellationToken);
    [Description("Removes all roles from a user.")]
    private static UserResponseDto ToResponse(Backend.Domain.Models.User user) =>
        new(user.Id, user.FullName, user.Email, user.Phone,
            new DateTimeOffset(DateTime.SpecifyKind(user.CreatedAt, DateTimeKind.Utc)),
            user.UserRoles
                .Where(userRole => userRole.Role.IsActive && !userRole.Role.IsDeleted)
                .Select(userRole => userRole.Role.Name)
                .OrderBy(name => name)
                .ToArray());
}
