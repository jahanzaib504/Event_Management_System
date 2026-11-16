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
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<RoleResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RoleResponse>>>> List(CancellationToken cancellationToken) =>
        Ok(ApiResponse<IReadOnlyList<RoleResponse>>.Create(
            await roleService.GetRolesAsync(cancellationToken),
            StatusCodes.Status200OK,
            "Roles retrieved successfully."));

    [HttpGet("permissions")]
    [HasPermission(Permissions.Roles.View)]
    [ApiOperation("List permissions", "Returns the permission catalog available for role assignment.")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PermissionResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PermissionResponse>>>> ListPermissions(
        CancellationToken cancellationToken) =>
        Ok(ApiResponse<IReadOnlyList<PermissionResponse>>.Create(
            await roleService.GetPermissionsAsync(cancellationToken),
            StatusCodes.Status200OK,
            "Permissions retrieved successfully."));

    [HttpGet("{id:int}")]
    [HasPermission(Permissions.Roles.View)]
    [ApiOperation("Get a role", "Returns a non-deleted role and its assigned permissions.")]
    [ProducesResponseType(typeof(ApiResponse<RoleResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<RoleResponse>>> Get(int id, CancellationToken cancellationToken) =>
        Ok(ApiResponse<RoleResponse>.Create(
            await roleService.GetRoleAsync(id, cancellationToken),
            StatusCodes.Status200OK,
            "Role retrieved successfully."));

    [HttpPost]
    [HasPermission(Permissions.Roles.Create)]
    [ApiOperation("Create a role", "Creates an active role without assigned permissions.")]
    [ProducesResponseType(typeof(ApiResponse<RoleResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<RoleResponse>>> Create(
        CreateRoleRequest request,
        CancellationToken cancellationToken)
    {
        var role = await roleService.CreateRoleAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = role.Id },
            ApiResponse<RoleResponse>.Create(role, StatusCodes.Status201Created, "Role created successfully."));
    }

    [HttpPut("{id:int}/permissions")]
    [HasPermission(Permissions.Roles.AssignPermissions)]
    [ApiOperation("Replace role permissions", "Replaces all permissions assigned to a role; an empty list removes all assignments.")]
    [ProducesResponseType(typeof(ApiResponse<RoleResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<RoleResponse>>> SetPermissions(
        int id,
        SetRolePermissionsRequest request,
        CancellationToken cancellationToken) =>
        Ok(ApiResponse<RoleResponse>.Create(
            await roleService.SetRolePermissionsAsync(id, request, cancellationToken),
            StatusCodes.Status200OK,
            "Role permissions updated successfully."));

    [HttpDelete("{id:int}")]
    [HasPermission(Permissions.Roles.AssignPermissions)]
    [ApiOperation("Delete a role", "Soft-deletes a custom role. Default roles cannot be deleted.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await roleService.DeleteRoleAsync(id, cancellationToken);
        return NoContent();
    }
}
