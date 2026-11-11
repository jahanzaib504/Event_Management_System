using Backend.Application.Dtos.User;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

/// <summary>Signed-in user profile and administrator account management.</summary>
[ApiController]
[Authorize]
[Route("api/users")]
[Produces("application/json")]
public sealed class UsersController(
    IUserService userService,
    ICurrentUserService currentUser) : ControllerBase
{
    /// <summary>Gets the signed-in user's profile.</summary>
    [HttpGet("me")]
    [ProducesResponseType<UserResponseDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UserResponseDto>> GetMe(CancellationToken cancellationToken) =>
        Ok(await userService.GetByIdAsync(RequireUserId(), cancellationToken));

    /// <summary>Updates the signed-in user's name and phone number.</summary>
    [HttpPut("me")]
    [ProducesResponseType<UserResponseDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UserResponseDto>> UpdateMe(
        UpdateUserProfileRequest request,
        CancellationToken cancellationToken) =>
        Ok(await userService.UpdateProfileAsync(RequireUserId(), request, cancellationToken));

    /// <summary>Lists user accounts. Requires the Admin role.</summary>
    [Authorize(Roles = "Admin")]
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<UserResponseDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<UserResponseDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await userService.GetAllAsync(cancellationToken));

    /// <summary>Assigns an existing role to a user. Requires the Admin role.</summary>
    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}/role")]
    [ProducesResponseType<UserResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponseDto>> UpdateRole(
        int id,
        UpdateUserRoleRequest request,
        CancellationToken cancellationToken) =>
        Ok(await userService.UpdateRoleAsync(id, request.Role, cancellationToken));

    private int RequireUserId() => currentUser.GetCurrentUserId()
        ?? throw new UnauthorizedException("The authenticated user identifier is missing.");
}
