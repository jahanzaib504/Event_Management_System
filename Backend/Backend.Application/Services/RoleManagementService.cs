using System.ComponentModel;
using Backend.Application.Dtos.Role;
using Backend.Application.Authorization;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces;
using Backend.Domain.Models;
using Backend.Infrastructure.Interfaces;

namespace Backend.Application.Services;

public sealed class RoleManagementService(
    IRoleRepository roleRepository,
    ICurrentUserService currentUserService) : IRoleManagementService
{
    [Description("Lists all roles.")]
    public async Task<IReadOnlyList<RoleResponse>> GetRolesAsync(CancellationToken cancellationToken)
    {
        return (await roleRepository.GetAllAsync(cancellationToken))
            .Select(ToResponse)
            .ToArray();
    }

    [Description("Gets a role and its permissions by identifier.")]
    public async Task<RoleResponse> GetRoleAsync(
        [Description("The role identifier.")] int id,
        CancellationToken cancellationToken)
    {
        var role = await roleRepository.GetByIdWithPermissionsAsync(id, cancellationToken)
            ?? throw new NotFoundException("Role was not found.");
        return ToResponse(role);
    }

    [Description("Lists all permissions available for roles.")]
    public async Task<IReadOnlyList<PermissionResponse>> GetPermissionsAsync(
        CancellationToken cancellationToken)
    {
        return (await roleRepository.GetAllPermissionsAsync(cancellationToken))
            .Select(permission => new PermissionResponse(
                permission.Id, permission.Name, permission.Description))
            .ToArray();
    }

    [Description("Creates a role with the supplied name and optional description.")]
    public async Task<RoleResponse> CreateRoleAsync(
        [Description("The role name and optional description.")] CreateRoleRequest request,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new BadRequestException("Role name is required.");
        if (await roleRepository.GetByNameAsync(name, cancellationToken) is not null)
            throw new ConflictException("A role with this name already exists.");

        var userId = RequireUserId();
        var role = await roleRepository.AddAsync(new Role
        {
            Name = name,
            Description = request.Description?.Trim(),
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow,
            IsActive = true,
            IsDeleted = false
        }, cancellationToken);

        return ToResponse(role);
    }

    [Description("Replaces the permissions assigned to a role.")]
    public async Task<RoleResponse> SetRolePermissionsAsync(
        [Description("The role identifier.")] int roleId,
        [Description("The permission names to assign to the role.")] SetRolePermissionsRequest request,
        CancellationToken cancellationToken)
    {
        var role = await roleRepository.GetByIdWithPermissionsAsync(roleId, cancellationToken)
            ?? throw new NotFoundException("Role was not found.");
        var userId = RequireUserId();
        if (IsDefaultRole(role.Name) || role.UserRoles.Any(userRole => userRole.UserId == userId))
            throw new ForbiddenException("You cannot change permissions for a default role or a role assigned to your account.");

        var permissionNames = request.PermissionNames
            .Select(name => name?.Trim() ?? string.Empty)
            .ToArray();
        if (permissionNames.Any(string.IsNullOrWhiteSpace))
            throw new BadRequestException("Permission names cannot be empty.");

        var distinctNames = permissionNames
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var permissions = await roleRepository.GetPermissionsByNamesAsync(distinctNames, cancellationToken);
        var matchedNames = permissions
            .Select(permission => permission.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missingNames = distinctNames
            .Where(name => !matchedNames.Contains(name))
            .ToArray();
        if (missingNames.Length > 0)
            throw new BadRequestException($"Unknown permission name(s): {string.Join(", ", missingNames)}.");

        await roleRepository.ReplacePermissionsAsync(
            roleId,
            permissions.Select(permission => permission.Id).ToArray(),
            userId,
            cancellationToken);

        return new RoleResponse(
            role.Id,
            role.Name,
            role.Description,
            role.IsActive,
            permissions.Select(permission => permission.Name).OrderBy(name => name).ToArray());
    }

    [Description("Deletes a role that is not a default role or assigned to the current user.")]
    public async Task DeleteRoleAsync(
        [Description("The role identifier.")] int roleId,
        CancellationToken cancellationToken)
    {
        var role = await roleRepository.GetByIdWithPermissionsAsync(roleId, cancellationToken)
            ?? throw new NotFoundException("Role was not found.");
        var userId = RequireUserId();
        if (IsDefaultRole(role.Name))
            throw new ForbiddenException("Default roles cannot be deleted.");
        if (role.UserRoles.Any(userRole => userRole.UserId == userId))
            throw new ForbiddenException("You cannot delete a role assigned to your account.");

        await roleRepository.DeleteAsync(roleId, userId, cancellationToken);
    }

    private int RequireUserId() =>
        currentUserService.GetCurrentUserId()
        ?? throw new UnauthorizedException("User is not authenticated.");

    // private void EnsurePermission(string permission)
    // {
    //     if (!currentUserService.DoesUserHasPermission(permission))
    //         throw new ForbiddenException("You do not have permission to manage roles.");
    // }

    private static RoleResponse ToResponse(Role role) =>
        new(
            role.Id,
            role.Name,
            role.Description,
            role.IsActive,
            role.RolePermissions
                .Select(rolePermission => rolePermission.Permission.Name)
                .OrderBy(name => name)
                .ToArray());

    private static bool IsDefaultRole(string name) =>
        name.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Organizer", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Attendee", StringComparison.OrdinalIgnoreCase);
}
