using Backend.Api.Documentation;
using Backend.Application.Dtos.Api;
using Backend.Application.Dtos.Events;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/registrations")]
[Produces("application/json")]
public sealed class RegistrationsController(
    IEventManagementService service,
    ICurrentUserService current) : ControllerBase
{
    [HttpPost]
    [ApiOperation("Create a registration", "Reserves the requested quantity of tickets for the signed-in attendee.")]
    [ProducesResponseType(typeof(RegistrationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<RegistrationResponse>> Create(
        CreateRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        var registration = await service.CreateRegistrationAsync(request, RequireUserId(), cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = registration.Id }, registration);
    }

    [HttpGet("mine")]
    [ApiOperation("List my registrations", "Returns registrations belonging to the signed-in attendee.")]
    [ProducesResponseType(typeof(IReadOnlyList<RegistrationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IReadOnlyList<RegistrationResponse>>> Mine(
        CancellationToken cancellationToken) =>
        Ok(await service.GetMyRegistrationsAsync(RequireUserId(), cancellationToken));

    [HttpGet]
    [Authorize(Roles = "Admin")]
    [ApiOperation("List all registrations", "Returns all non-deleted registrations. Requires the Admin role.")]
    [ProducesResponseType(typeof(IReadOnlyList<RegistrationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IReadOnlyList<RegistrationResponse>>> All(
        CancellationToken cancellationToken) =>
        Ok(await service.GetAllRegistrationsAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [ApiOperation("Get a registration", "Returns a registration owned by the signed-in attendee or an administrator.")]
    [ProducesResponseType(typeof(RegistrationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<RegistrationResponse>> Get(
        int id,
        CancellationToken cancellationToken) =>
        Ok(await service.GetRegistrationAsync(id, RequireUserId(), IsAdmin, cancellationToken));

    [HttpDelete("{id:int}")]
    [ApiOperation("Cancel a registration", "Cancels a registration and releases its reserved ticket inventory.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
    {
        await service.CancelRegistrationAsync(id, RequireUserId(), IsAdmin, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:int}/cancel")]
    [ApiOperation("Cancel a registration", "Cancels a registration and releases its reserved ticket inventory.")]
    [ProducesResponseType(typeof(RegistrationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<RegistrationResponse>> CancelPost(
        int id,
        CancellationToken cancellationToken) =>
        Ok(await service.CancelRegistrationAsync(id, RequireUserId(), IsAdmin, cancellationToken));

    private bool IsAdmin => current.GetCurrentUserRole() == "Admin";

    private int RequireUserId() => current.GetCurrentUserId()
        ?? throw new UnauthorizedException("Sign in is required.");
}
