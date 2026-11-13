using Backend.Api.Authorization;
using Backend.Api.Documentation;
using Backend.Application.Authorization;
using Backend.Application.Dtos.Api;
using Backend.Application.Dtos.Role;
using Backend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/roles")]
[Produces("application/json")]
public sealed class RolesController(IRoleManagementService roleService) : ControllerBase
{
    [HttpGet]
    [HasPermission(Permissions.Roles.View)]
    [ApiOperation("List roles", "Returns non-deleted roles and their assigned permission names.")]
    [ProducesResponseType(typeof(IReadOnlyList<RoleResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<RoleResponse>>> List(CancellationToken cancellationToken) =>
        Ok(await roleService.GetRolesAsync(cancellationToken));

    [HttpGet("permissions")]
    [HasPermission(Permissions.Roles.View)]
    [ApiOperation("List permissions", "Returns the permission catalog available for role assignment.")]
    [ProducesResponseType(typeof(IReadOnlyList<PermissionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<PermissionResponse>>> ListPermissions(
        CancellationToken cancellationToken) =>
        Ok(await roleService.GetPermissionsAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [HasPermission(Permissions.Roles.View)]
    [ApiOperation("Get a role", "Returns a non-deleted role and its assigned permissions.")]
    [ProducesResponseType(typeof(RoleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoleResponse>> Get(int id, CancellationToken cancellationToken) =>
        Ok(await roleService.GetRoleAsync(id, cancellationToken));

    [HttpPost]
    [HasPermission(Permissions.Roles.Create)]
    [ApiOperation("Create a role", "Creates an active role without assigned permissions.")]
    [ProducesResponseType(typeof(RoleResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RoleResponse>> Create(
        CreateRoleRequest request,
        CancellationToken cancellationToken)
    {
        var role = await roleService.CreateRoleAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = role.Id }, role);
    }

    [HttpPut("{id:int}/permissions")]
    [HasPermission(Permissions.Roles.AssignPermissions)]
    [ApiOperation("Replace role permissions", "Replaces all permissions assigned to a role; an empty list removes all assignments.")]
    [ProducesResponseType(typeof(RoleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoleResponse>> SetPermissions(
        int id,
        SetRolePermissionsRequest request,
        CancellationToken cancellationToken) =>
        Ok(await roleService.SetRolePermissionsAsync(id, request, cancellationToken));
}
