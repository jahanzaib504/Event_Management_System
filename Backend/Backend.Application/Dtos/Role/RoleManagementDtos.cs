using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Dtos.Role;

/// <summary>Payload for creating a role.</summary>
public sealed record CreateRoleRequest
{
    [Required, StringLength(50, MinimumLength = 1)]
    public required string Name { get; init; }

    [StringLength(255)]
    public string? Description { get; init; }
}

/// <summary>Payload replacing the permissions assigned to a role.</summary>
public sealed record SetRolePermissionsRequest
{
    [Required]
    public required IReadOnlyList<string> PermissionNames { get; init; }
}

/// <summary>Role details and its assigned permission names.</summary>
public sealed record RoleResponse(
    int Id,
    string Name,
    string? Description,
    bool IsActive,
    IReadOnlyList<string> Permissions);

/// <summary>Permission available for assignment to a role.</summary>
public sealed record PermissionResponse(int Id, string Name, string? Description);

/// <summary>Payload replacing the permissions assigned to a role.</summary>
public sealed record SetRoleRequestDto
{
    [Required]
    public required IReadOnlyList<string> Roles { get; init; }
}