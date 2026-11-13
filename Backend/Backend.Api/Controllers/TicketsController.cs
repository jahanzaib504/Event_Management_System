using Backend.Api.Authorization;
using Backend.Api.Documentation;
using Backend.Application.Authorization;
using Backend.Application.Dtos.Api;
using Backend.Application.Dtos.Events;
using Backend.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/events/{eventId:int}/tickets")]
[Produces("application/json")]
public sealed class TicketsController(
    ITicketService service) : ControllerBase
{
    [HttpGet("{ticketId:int}")]
    [HasPermission(Permissions.Tickets.ViewOwn)]
    [ApiOperation("Get a managed ticket tier", "Returns a ticket tier belonging to an event managed by the caller, or any event when the caller has the all-tickets view permission.")]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TicketResponse>> Get(
        int eventId,
        int ticketId,
        CancellationToken cancellationToken) =>
        Ok(await service.GetManagedTicketAsync(
            eventId, ticketId, cancellationToken));

    [HttpPost]
    [HasPermission(Permissions.Tickets.Create)]
    [ApiOperation("Create a ticket tier", "Adds a ticket tier to an event managed by the caller or an event the caller may manage globally.")]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TicketResponse>> Create(
        int eventId,
        TicketUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var ticket = await service.CreateTicketAsync(
            eventId, request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { eventId, ticketId = ticket.Id }, ticket);
    }

    [HttpPut("{ticketId:int}")]
    [HasPermission(Permissions.Tickets.UpdateOwn)]
    [ApiOperation("Update a ticket tier", "Replaces a ticket tier's name, price, inventory, and sales window.")]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TicketResponse>> Update(
        int eventId,
        int ticketId,
        TicketUpsertRequest request,
        CancellationToken cancellationToken) =>
        Ok(await service.UpdateTicketAsync(
            eventId, ticketId, request, cancellationToken));

    [HttpDelete("{ticketId:int}")]
    [HasPermission(Permissions.Tickets.DeleteOwn)]
    [ApiOperation("Delete a ticket tier", "Soft-deletes a ticket tier from an event.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(
        int eventId,
        int ticketId,
        CancellationToken cancellationToken)
    {
        await service.DeleteTicketAsync(
            eventId, ticketId, cancellationToken);
        return NoContent();
    }
}
