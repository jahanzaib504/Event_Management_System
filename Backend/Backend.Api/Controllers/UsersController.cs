using Backend.Api.Documentation;
using Backend.Application.Dtos.Api;
using Backend.Application.Dtos.Role;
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
    [ProducesResponseType(typeof(ApiResponse<UserResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<UserResponseDto>>> GetMe(CancellationToken cancellationToken) =>
        Ok(ApiResponse<UserResponseDto>.Create(
            await userService.GetByIdAsync(RequireUserId(), cancellationToken),
            StatusCodes.Status200OK,
            "Profile retrieved successfully."));

    [HttpPut("me")]
    [ApiOperation("Update my profile", "Updates the signed-in user's name and phone number.")]
    [ProducesResponseType(typeof(ApiResponse<UserResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<UserResponseDto>>> UpdateMe(
        UpdateUserProfileRequest request,
        CancellationToken cancellationToken) =>
        Ok(ApiResponse<UserResponseDto>.Create(
            await userService.UpdateProfileAsync(RequireUserId(), request, cancellationToken),
            StatusCodes.Status200OK,
            "Profile updated successfully."));

    [HttpGet]
    [Authorize(Roles = "Admin")]
    [ApiOperation("List users", "Returns user profiles. Requires the Admin role.")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<UserResponseDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<UserResponseDto>>>> GetAll(CancellationToken cancellationToken) =>
        Ok(ApiResponse<IReadOnlyList<UserResponseDto>>.Create(
            await userService.GetAllAsync(cancellationToken),
            StatusCodes.Status200OK,
            "Users retrieved successfully."));

    [HttpPatch("{id:int}/role")]
    [Authorize(Roles = "Admin")]
    [ApiOperation("Assign user roles", "Replaces a user's assigned roles with existing roles. Users cannot change their own roles.")]
    [ProducesResponseType(typeof(ApiResponse<UserResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<UserResponseDto>>> SetRolesAsync(
        int id,
        SetRoleRequestDto request,
        CancellationToken cancellationToken) =>
        Ok(ApiResponse<UserResponseDto>.Create(
            await userService.SetRolesAsync(id,  RequireUserId(), request, cancellationToken),
            StatusCodes.Status200OK,
            "User roles updated successfully."));

    private int RequireUserId() => currentUser.GetCurrentUserId()
        ?? throw new UnauthorizedException("The authenticated user identifier is missing.");
}
