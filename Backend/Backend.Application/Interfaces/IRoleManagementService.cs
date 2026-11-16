using Backend.Application.Dtos.Role;

namespace Backend.Application.Interfaces;

public interface IRoleManagementService
{
    Task<IReadOnlyList<RoleResponse>> GetRolesAsync(CancellationToken cancellationToken);
    Task<RoleResponse> GetRoleAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<PermissionResponse>> GetPermissionsAsync(CancellationToken cancellationToken);
    Task<RoleResponse> CreateRoleAsync(CreateRoleRequest request, CancellationToken cancellationToken);
    Task<RoleResponse> SetRolePermissionsAsync(
        int roleId,
        SetRolePermissionsRequest request,
        CancellationToken cancellationToken);
    Task DeleteRoleAsync(int roleId, CancellationToken cancellationToken);
}
