using Backend.Application.Dtos.Events;
using Backend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController, Route("api/events/{eventId:int}/tickets")]
public sealed class TicketsController(IEventManagementService service,ICurrentUserService current):ControllerBase
{
    [Authorize(Roles="Organizer,Admin"),HttpPost] public async Task<IActionResult> Create(int eventId,TicketUpsertRequest r,CancellationToken ct)=>Ok(await service.CreateTicketAsync(eventId,r,current.GetCurrentUserId()!.Value,Admin,ct));
    [Authorize(Roles="Organizer,Admin"),HttpPut("{ticketId:int}")] public async Task<IActionResult> Update(int eventId,int ticketId,TicketUpsertRequest r,CancellationToken ct)=>Ok(await service.UpdateTicketAsync(eventId,ticketId,r,current.GetCurrentUserId()!.Value,Admin,ct));
    [Authorize(Roles="Organizer,Admin"),HttpDelete("{ticketId:int}")] public async Task<IActionResult> Delete(int eventId,int ticketId,CancellationToken ct){await service.DeleteTicketAsync(eventId,ticketId,current.GetCurrentUserId()!.Value,Admin,ct);return NoContent();}
    private bool Admin=>current.GetCurrentUserRole()=="Admin";
}
