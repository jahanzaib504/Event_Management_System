using Backend.Api.Documentation;
using Backend.Application.Dtos.Api;
using Backend.Application.Dtos.User;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/users")]
[Produces("application/json")]
public sealed class UsersController(
    IUserService userService,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet("me")]
    [ApiOperation("Get my profile", "Returns the signed-in user's profile.")]
    [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<UserResponseDto>> GetMe(CancellationToken cancellationToken) =>
        Ok(await userService.GetByIdAsync(RequireUserId(), cancellationToken));

    [HttpPut("me")]
    [ApiOperation("Update my profile", "Updates the signed-in user's name and phone number.")]
    [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<UserResponseDto>> UpdateMe(
        UpdateUserProfileRequest request,
        CancellationToken cancellationToken) =>
        Ok(await userService.UpdateProfileAsync(RequireUserId(), request, cancellationToken));

    [HttpGet]
    [Authorize(Roles = "Admin")]
    [ApiOperation("List users", "Returns user profiles. Requires the Admin role.")]
    [ProducesResponseType(typeof(IReadOnlyList<UserResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IReadOnlyList<UserResponseDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await userService.GetAllAsync(cancellationToken));

    [HttpPatch("{id:int}/role")]
    [Authorize(Roles = "Admin")]
    [ApiOperation("Assign a user role", "Replaces a user's role with an existing role. Requires the Admin role.")]
    [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<UserResponseDto>> UpdateRole(
        int id,
        UpdateUserRoleRequest request,
        CancellationToken cancellationToken) =>
        Ok(await userService.UpdateRoleAsync(id, request, RequireUserId(), cancellationToken));

    private int RequireUserId() => currentUser.GetCurrentUserId()
        ?? throw new UnauthorizedException("The authenticated user identifier is missing.");
}
