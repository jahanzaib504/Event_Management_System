using Backend.Application.Dtos.Events;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController,Authorize,Route("api/registrations")]
public sealed class RegistrationsController(IEventManagementService service,ICurrentUserService current):ControllerBase
{
    [HttpPost] public async Task<IActionResult> Create(CreateRegistrationRequest r,CancellationToken ct)=>Ok(await service.CreateRegistrationAsync(r,Id(),ct));
    [HttpGet("mine")] public async Task<IActionResult> Mine(CancellationToken ct)=>Ok(await service.GetMyRegistrationsAsync(Id(),ct));
    [Authorize(Roles="Admin"),HttpGet] public async Task<IActionResult> All(CancellationToken ct)=>Ok(await service.GetAllRegistrationsAsync(ct));
    [HttpGet("{id:int}")] public async Task<IActionResult> Get(int id,CancellationToken ct)=>Ok(await service.GetRegistrationAsync(id,Id(),Admin,ct));
    [HttpDelete("{id:int}")] public async Task<IActionResult> Cancel(int id,CancellationToken ct)=>Ok(await service.CancelRegistrationAsync(id,Id(),Admin,ct));
    [HttpPost("{id:int}/cancel")] public async Task<IActionResult> CancelPost(int id,CancellationToken ct)=>Ok(await service.CancelRegistrationAsync(id,Id(),Admin,ct));
    private bool Admin=>current.GetCurrentUserRole()=="Admin";
    private int Id()=>current.GetCurrentUserId()??throw new UnauthorizedException("Sign in is required.");
}
