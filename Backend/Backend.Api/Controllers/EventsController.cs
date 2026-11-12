using Backend.Application.Dtos.Events;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController, Route("api/events")]
public sealed class EventsController(IEventManagementService service, ICurrentUserService current) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> Browse([FromQuery]string? search,[FromQuery]int? categoryId,[FromQuery]DateTimeOffset? from,[FromQuery]DateTimeOffset? to,[FromQuery]int page=1,[FromQuery]int pageSize=12,CancellationToken ct=default)=>Ok(await service.GetPublishedEventsAsync(search,categoryId,from,to,page,pageSize,ct));
    [HttpGet("{id:int}")] public async Task<IActionResult> Detail(int id,CancellationToken ct)=>Ok(await service.GetPublishedEventAsync(id,ct));
    [HttpGet("{id:int}/tickets")] public async Task<IActionResult> Tickets(int id,CancellationToken ct)=>Ok(await service.GetPublishedTicketsAsync(id,ct));
    [Authorize(Roles="Organizer,Admin"),HttpGet("managed")] public async Task<IActionResult> Managed(CancellationToken ct)=>Ok(await service.GetManagedEventsAsync(Id(),Admin,ct));
    [Authorize(Roles="Organizer,Admin"),HttpPost] public async Task<IActionResult> Create(EventUpsertRequest r,CancellationToken ct){var e=await service.CreateEventAsync(r,Id(),ct);return CreatedAtAction(nameof(Detail),new{id=e.Id},e);}
    [Authorize(Roles="Organizer,Admin"),HttpPut("{id:int}")] public async Task<IActionResult> Update(int id,EventUpsertRequest r,CancellationToken ct)=>Ok(await service.UpdateEventAsync(id,r,Id(),Admin,ct));
    [Authorize(Roles="Organizer,Admin"),HttpPatch("{id:int}/status")] public async Task<IActionResult> Status(int id,UpdateEventStatusRequest r,CancellationToken ct)=>Ok(await service.UpdateEventStatusAsync(id,r.Status,Id(),Admin,ct));
    [Authorize(Roles="Organizer,Admin"),HttpDelete("{id:int}")] public async Task<IActionResult> Delete(int id,CancellationToken ct){await service.DeleteEventAsync(id,Id(),Admin,ct);return NoContent();}
    private bool Admin=>current.GetCurrentUserRole()=="Admin";
    private int Id()=>current.GetCurrentUserId()??throw new UnauthorizedException("Sign in is required.");
}
