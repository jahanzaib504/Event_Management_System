using Backend.Application.Dtos.Auth;
using Backend.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

/// <summary>Account registration and token authentication.</summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    /// <summary>Creates an attendee account and returns a bearer token.</summary>
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponseDto>> Register(
        AuthRegisterRequestDto request,
        CancellationToken cancellationToken)
    {
        var response = await authService.RegisterUserAsync(request, cancellationToken);
        return Created("/api/users/me", response);
    }

    /// <summary>Authenticates an account and returns a bearer token.</summary>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login(
        AuthLoginRequestDto request,
        CancellationToken cancellationToken) =>
        Ok(await authService.LoginAsync(request, cancellationToken));
}
