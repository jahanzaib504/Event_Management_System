using Backend.Api.Authorization;
using Backend.Api.Documentation;
using Backend.Application.Authorization;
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
    IEventService service,
    ITicketService ticketService) : ControllerBase
{
    [HttpGet]
    [ApiOperation("Browse published events", "Searches and filters published events with paging.")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<EventResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<EventResponse>>>> Browse(
        [FromQuery] string? search,
        [FromQuery] int? categoryId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12,
        CancellationToken cancellationToken = default) =>
        Ok(ApiResponse<IReadOnlyList<EventResponse>>.Create(
            await service.GetPublishedEventsAsync(
                search, categoryId, from, to, page, pageSize, cancellationToken),
            StatusCodes.Status200OK,
            "Events retrieved successfully."));

    [HttpGet("{id:int}")]
    [ApiOperation("Get a published event", "Returns published event details by identifier.")]
    [ProducesResponseType(typeof(ApiResponse<EventResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<EventResponse>>> Detail(int id, CancellationToken cancellationToken) =>
        Ok(ApiResponse<EventResponse>.Create(
            await service.GetPublishedEventAsync(id, cancellationToken),
            StatusCodes.Status200OK,
            "Event retrieved successfully."));

    [HttpGet("{id:int}/tickets")]
    [ApiOperation("List event tickets", "Returns ticket tiers currently available for sale.")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TicketResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TicketResponse>>>> Tickets(
        int id,
        CancellationToken cancellationToken) =>
        Ok(ApiResponse<IReadOnlyList<TicketResponse>>.Create(
            await ticketService.GetPublishedTicketsAsync(id, cancellationToken),
            StatusCodes.Status200OK,
            "Tickets retrieved successfully."));

    [HttpGet("managed")]
    [HasPermission(Permissions.Events.ViewOwn)]
    [ApiOperation("List managed events", "Lists events owned by the signed-in organizer, or all active events for a caller with the all-events view permission.")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<EventResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<EventResponse>>>> Managed(CancellationToken cancellationToken) =>
        Ok(ApiResponse<IReadOnlyList<EventResponse>>.Create(
            await service.GetManagedEventsAsync(cancellationToken),
            StatusCodes.Status200OK,
            "Managed events retrieved successfully."));

    [HttpGet("{id:int}/managed")]
    [HasPermission(Permissions.Events.ViewOwn)]
    [ApiOperation("Get a managed event", "Returns event details when the signed-in organizer owns the event or the caller has the all-events view permission.")]
    [ProducesResponseType(typeof(ApiResponse<EventResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<EventResponse>>> ManagedDetail(
        int id,
        CancellationToken cancellationToken) =>
        Ok(ApiResponse<EventResponse>.Create(
            await service.GetManagedEventAsync(id, cancellationToken),
            StatusCodes.Status200OK,
            "Event retrieved successfully."));

    [HttpPost]
    [HasPermission(Permissions.Events.Create)]
    [ApiOperation("Create an event", "Creates a draft event for the signed-in organizer.")]
    [ProducesResponseType(typeof(ApiResponse<EventResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<EventResponse>>> Create(
        EventUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var created = await service.CreateEventAsync(request,  cancellationToken);
        return CreatedAtAction(nameof(ManagedDetail), new { id = created.Id },
            ApiResponse<EventResponse>.Create(created, StatusCodes.Status201Created, "Event created successfully."));
    }

    [HttpPut("{id:int}")]
    [HasPermission(Permissions.Events.UpdateOwn)]
    [ApiOperation("Update an event", "Replaces an event's editable details.")]
    [ProducesResponseType(typeof(ApiResponse<EventResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<EventResponse>>> Update(
        int id,
        EventUpsertRequest request,
        CancellationToken cancellationToken) =>
        Ok(ApiResponse<EventResponse>.Create(
            await service.UpdateEventAsync(id, request, cancellationToken),
            StatusCodes.Status200OK,
            "Event updated successfully."));

    [HttpPatch("{id:int}/status")]
    [HasPermission(Permissions.Events.UpdateOwn)]
    [ApiOperation("Update event status", "Changes an event lifecycle status.")]
    [ProducesResponseType(typeof(ApiResponse<EventResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<EventResponse>>> Status(
        int id,
        UpdateEventStatusRequest request,
        CancellationToken cancellationToken) =>
        Ok(ApiResponse<EventResponse>.Create(
            await service.UpdateEventStatusAsync(id, request.Status, cancellationToken),
            StatusCodes.Status200OK,
            "Event status updated successfully."));

    [HttpDelete("{id:int}")]
    [HasPermission(Permissions.Events.DeleteOwn)]
    [ApiOperation("Delete an event", "Soft-deletes an event owned by the signed-in organizer or administrator.")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse>> Delete(int id, CancellationToken cancellationToken)
    {
        await service.DeleteEventAsync(id, cancellationToken);
        return Ok(ApiResponse.Create(StatusCodes.Status200OK, "Event deleted successfully."));
    }

}
