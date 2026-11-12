using Backend.Api.Documentation;
using Backend.Application.Dtos.Api;
using Backend.Application.Dtos.Events;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/events")]
[Produces("application/json")]
public sealed class EventsController(
    IEventManagementService service,
    ICurrentUserService current) : ControllerBase
{
    [HttpGet]
    [ApiOperation("Browse published events", "Searches and filters published events with paging.")]
    [ProducesResponseType(typeof(IReadOnlyList<EventResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IReadOnlyList<EventResponse>>> Browse(
        [FromQuery] string? search,
        [FromQuery] int? categoryId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12,
        CancellationToken cancellationToken = default) =>
        Ok(await service.GetPublishedEventsAsync(
            search, categoryId, from, to, page, pageSize, cancellationToken));

    [HttpGet("{id:int}")]
    [ApiOperation("Get a published event", "Returns published event details by identifier.")]
    [ProducesResponseType(typeof(EventResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<EventResponse>> Detail(int id, CancellationToken cancellationToken) =>
        Ok(await service.GetPublishedEventAsync(id, cancellationToken));

    [HttpGet("{id:int}/tickets")]
    [ApiOperation("List event tickets", "Returns ticket tiers currently available for sale.")]
    [ProducesResponseType(typeof(IReadOnlyList<TicketResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IReadOnlyList<TicketResponse>>> Tickets(
        int id,
        CancellationToken cancellationToken) =>
        Ok(await service.GetPublishedTicketsAsync(id, cancellationToken));

    [HttpGet("managed")]
    [Authorize(Roles = "Organizer,Admin")]
    [ApiOperation("List managed events", "Lists events owned by the signed-in organizer or all active events for an administrator.")]
    [ProducesResponseType(typeof(IReadOnlyList<EventResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IReadOnlyList<EventResponse>>> Managed(CancellationToken cancellationToken) =>
        Ok(await service.GetManagedEventsAsync(RequireUserId(), IsAdmin, cancellationToken));

    [HttpGet("{id:int}/managed")]
    [Authorize(Roles = "Organizer,Admin")]
    [ApiOperation("Get a managed event", "Returns event details when the signed-in organizer owns the event or is an administrator.")]
    [ProducesResponseType(typeof(EventResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<EventResponse>> ManagedDetail(
        int id,
        CancellationToken cancellationToken) =>
        Ok(await service.GetManagedEventAsync(id, RequireUserId(), IsAdmin, cancellationToken));

    [HttpPost]
    [Authorize(Roles = "Organizer,Admin")]
    [ApiOperation("Create an event", "Creates a draft event for the signed-in organizer.")]
    [ProducesResponseType(typeof(EventResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<EventResponse>> Create(
        EventUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var created = await service.CreateEventAsync(request, RequireUserId(), cancellationToken);
        return CreatedAtAction(nameof(ManagedDetail), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Organizer,Admin")]
    [ApiOperation("Update an event", "Replaces an event's editable details.")]
    [ProducesResponseType(typeof(EventResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<EventResponse>> Update(
        int id,
        EventUpsertRequest request,
        CancellationToken cancellationToken) =>
        Ok(await service.UpdateEventAsync(id, request, RequireUserId(), IsAdmin, cancellationToken));

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "Organizer,Admin")]
    [ApiOperation("Update event status", "Changes an event lifecycle status.")]
    [ProducesResponseType(typeof(EventResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<EventResponse>> Status(
        int id,
        UpdateEventStatusRequest request,
        CancellationToken cancellationToken) =>
        Ok(await service.UpdateEventStatusAsync(id, request.Status, RequireUserId(), IsAdmin, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Organizer,Admin")]
    [ApiOperation("Delete an event", "Soft-deletes an event owned by the signed-in organizer or administrator.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await service.DeleteEventAsync(id, RequireUserId(), IsAdmin, cancellationToken);
        return NoContent();
    }

    private bool IsAdmin => current.GetCurrentUserRole() == "Admin";

    private int RequireUserId() => current.GetCurrentUserId()
        ?? throw new UnauthorizedException("Sign in is required.");
}
