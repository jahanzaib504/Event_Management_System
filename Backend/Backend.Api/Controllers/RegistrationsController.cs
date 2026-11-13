using Backend.Api.Authorization;
using Backend.Api.Documentation;
using Backend.Application.Authorization;
using Backend.Application.Dtos.Api;
using Backend.Application.Dtos.Events;
using Backend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;
// All task related to registrations can only be performed by an authorized user
[ApiController]
[Authorize]
[Route("api/registrations")]
[Produces("application/json")]
public sealed class RegistrationsController(
    IRegistrationService service) : ControllerBase
{
    [HttpPost]
    [HasPermission(Permissions.Registrations.Create)]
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
        var registration = await service.CreateRegistrationAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = registration.Id }, registration);
    }

    [HttpGet("mine"), HasPermission(Permissions.Registrations.ViewOwn)]
    [ApiOperation("List my registrations", "Returns registrations belonging to the signed-in attendee.")]
    [ProducesResponseType(typeof(IReadOnlyList<RegistrationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IReadOnlyList<RegistrationResponse>>> Mine(
        CancellationToken cancellationToken) =>
        Ok(await service.GetMyRegistrationsAsync(cancellationToken));

    [HttpGet]
    [HasPermission(Permissions.Registrations.View)]
    [ApiOperation("List all registrations", "Returns all non-deleted registrations. Requires the View permission.")]
    [ProducesResponseType(typeof(IReadOnlyList<RegistrationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IReadOnlyList<RegistrationResponse>>> All(
        CancellationToken cancellationToken) =>
        Ok(await service.GetAllRegistrationsAsync(cancellationToken));

    [HttpGet("{id:int}"), HasPermission(Permissions.Registrations.ViewOwn)]
    [ApiOperation("Get a registration", "Returns a registration owned by the signed-in attendee or an administrator.")]
    [ProducesResponseType(typeof(RegistrationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<RegistrationResponse>> Get(
        int id,
        CancellationToken cancellationToken) =>
        Ok(await service.GetRegistrationAsync(id,  cancellationToken));

    [HttpDelete("{id:int}")]
    [HasPermission(Permissions.Registrations.DeleteOwn)]
    [ApiOperation("Cancel a registration", "Cancels a registration and releases its reserved ticket inventory.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
    {
        await service.CancelRegistrationAsync(id, cancellationToken);
        return NoContent();
    }

}
