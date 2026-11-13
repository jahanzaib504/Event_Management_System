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
    [ProducesResponseType(typeof(ApiResponse<RegistrationResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<RegistrationResponse>>> Create(
        CreateRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        var registration = await service.CreateRegistrationAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = registration.Id },
            ApiResponse<RegistrationResponse>.Create(
                registration, StatusCodes.Status201Created, "Registration created successfully."));
    }

    [HttpGet("mine"), HasPermission(Permissions.Registrations.ViewOwn)]
    [ApiOperation("List my registrations", "Returns registrations belonging to the signed-in attendee.")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<RegistrationResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RegistrationResponse>>>> Mine(
        CancellationToken cancellationToken) =>
        Ok(ApiResponse<IReadOnlyList<RegistrationResponse>>.Create(
            await service.GetMyRegistrationsAsync(cancellationToken),
            StatusCodes.Status200OK,
            "Registrations retrieved successfully."));

    [HttpGet]
    [HasPermission(Permissions.Registrations.View)]
    [ApiOperation("List all registrations", "Returns all non-deleted registrations. Requires the View permission.")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<RegistrationResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RegistrationResponse>>>> All(
        CancellationToken cancellationToken) =>
        Ok(ApiResponse<IReadOnlyList<RegistrationResponse>>.Create(
            await service.GetAllRegistrationsAsync(cancellationToken),
            StatusCodes.Status200OK,
            "Registrations retrieved successfully."));

    [HttpGet("{id:int}"), HasPermission(Permissions.Registrations.ViewOwn)]
    [ApiOperation("Get a registration", "Returns a registration owned by the signed-in attendee or an administrator.")]
    [ProducesResponseType(typeof(ApiResponse<RegistrationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<RegistrationResponse>>> Get(
        int id,
        CancellationToken cancellationToken) =>
        Ok(ApiResponse<RegistrationResponse>.Create(
            await service.GetRegistrationAsync(id, cancellationToken),
            StatusCodes.Status200OK,
            "Registration retrieved successfully."));

    [HttpDelete("{id:int}")]
    [HasPermission(Permissions.Registrations.DeleteOwn)]
    [ApiOperation("Cancel a registration", "Cancels a registration and releases its reserved ticket inventory.")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse>> Cancel(int id, CancellationToken cancellationToken)
    {
        await service.CancelRegistrationAsync(id, cancellationToken);
        return Ok(ApiResponse.Create(StatusCodes.Status200OK, "Registration cancelled successfully."));
    }

}
