using Backend.Domain.Models;
using Backend.Infrastructure.Data;
using Backend.Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories;

public sealed class RoleRepository(AppDbContext db) : IRoleRepository
{
    public async Task<IReadOnlyList<Role>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.Roles
            .AsNoTracking()
            .Include(role => role.RolePermissions)
                .ThenInclude(rolePermission => rolePermission.Permission)
            .Where(role => !role.IsDeleted)
            .OrderBy(role => role.Name)
            .ToListAsync(cancellationToken);

    public Task<Role?> GetByIdWithPermissionsAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        db.Roles
            .Include(role => role.RolePermissions)
                .ThenInclude(rolePermission => rolePermission.Permission)
            .Include(role => role.UserRoles)
            .SingleOrDefaultAsync(role => role.Id == id && !role.IsDeleted, cancellationToken);

    public Task<Role?> GetByNameAsync(string name, CancellationToken cancellationToken = default) =>
        db.Roles.SingleOrDefaultAsync(role => role.Name == name, cancellationToken);

    public async Task<IReadOnlyList<Permission>> GetAllPermissionsAsync(
        CancellationToken cancellationToken = default) =>
        await db.Permissions
            .AsNoTracking()
            .OrderBy(permission => permission.Name)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Permission>> GetPermissionsByNamesAsync(
        IReadOnlyCollection<string> names,
        CancellationToken cancellationToken = default) =>
        await db.Permissions
            .AsNoTracking()
            .Where(permission => names.Contains(permission.Name))
            .ToListAsync(cancellationToken);

    public async Task<Role> AddAsync(Role role, CancellationToken cancellationToken = default)
    {
        await db.Roles.AddAsync(role, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return role;
    }

    public async Task DeleteAsync(
        int roleId,
        int deletedBy,
        CancellationToken cancellationToken = default)
    {
        var role = await db.Roles.SingleAsync(item => item.Id == roleId, cancellationToken);
        role.IsDeleted = true;
        role.UpdatedAt = DateTime.UtcNow;
        role.UpdatedBy = deletedBy;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task ReplacePermissionsAsync(
        int roleId,
        IReadOnlyCollection<int> permissionIds,
        int updatedBy,
        CancellationToken cancellationToken = default)
    {
        var existingAssignments = await db.RolePermissions
            .Where(rolePermission => rolePermission.RoleId == roleId)
            .ToListAsync(cancellationToken);
        var desiredPermissionIds = permissionIds.ToHashSet();
        var assignmentsToRemove = existingAssignments
            .Where(assignment => !desiredPermissionIds.Contains(assignment.PermissionId))
            .ToArray();
        db.RolePermissions.RemoveRange(assignmentsToRemove);

        var now = DateTime.UtcNow;
        var existingPermissionIds = existingAssignments
            .Select(assignment => assignment.PermissionId)
            .ToHashSet();
        var newAssignments = desiredPermissionIds
            .Where(permissionId => !existingPermissionIds.Contains(permissionId))
            .Select(permissionId => new RolePermission
        {
            RoleId = roleId,
            PermissionId = permissionId,
            GrantedAt = now,
            GrantedBy = updatedBy
        });
        await db.RolePermissions.AddRangeAsync(newAssignments, cancellationToken);

        var role = await db.Roles.SingleAsync(item => item.Id == roleId, cancellationToken);
        role.UpdatedAt = now;
        role.UpdatedBy = updatedBy;
        await db.SaveChangesAsync(cancellationToken);
    }
    public async Task<IReadOnlyList<Role>> GetByNamesAsync(
    IEnumerable<string> roleNames,
    CancellationToken cancellationToken)
        {
            return await db.Roles
                .Where(role => role.IsActive &&
                            !role.IsDeleted &&
                            roleNames.Contains(role.Name))
                .ToListAsync(cancellationToken);
        }
}
