using Backend.Domain.Models;

namespace Backend.Infrastructure.Interfaces;

public interface IRoleRepository
{
    Task<IReadOnlyList<Role>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Role?> GetByIdWithPermissionsAsync(int id, CancellationToken cancellationToken = default);
    Task<Role?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Permission>> GetAllPermissionsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Permission>> GetPermissionsByNamesAsync(
        IReadOnlyCollection<string> names,
        CancellationToken cancellationToken = default);
    Task<Role> AddAsync(Role role, CancellationToken cancellationToken = default);
    Task DeleteAsync(int roleId, int deletedBy, CancellationToken cancellationToken = default);
    Task ReplacePermissionsAsync(
        int roleId,
        IReadOnlyCollection<int> permissionIds,
        int updatedBy,
        CancellationToken cancellationToken = default);
    public  Task<IReadOnlyList<Role>> GetByNamesAsync(
    IEnumerable<string> roleNames,
    CancellationToken cancellationToken);
}
