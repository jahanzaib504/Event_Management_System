using Backend.Api.Documentation;
using Backend.Application.Dtos.Api;
using Backend.Application.Dtos.Auth;
using Backend.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("register")]
    [ApiOperation("Register an account", "Creates an attendee account and returns an authentication token.")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<AuthResponseDto>>> Register(
        AuthRegisterRequestDto request,
        CancellationToken cancellationToken)
    {
        var response = await authService.RegisterUserAsync(request, cancellationToken);
        return Created("/api/users/me",
            ApiResponse<AuthResponseDto>.Create(response, StatusCodes.Status201Created, "Account registered successfully."));
    }

    [HttpPost("login")]
    [ApiOperation("Log in", "Authenticates an account and returns an authentication token.")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<AuthResponseDto>>> Login(
        AuthLoginRequestDto request,
        CancellationToken cancellationToken) =>
        Ok(ApiResponse<AuthResponseDto>.Create(
            await authService.LoginAsync(request, cancellationToken),
            StatusCodes.Status200OK,
            "Login successful."));
}
