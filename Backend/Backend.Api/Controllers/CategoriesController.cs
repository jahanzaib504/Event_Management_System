using Backend.Api.Authorization;
using Backend.Application.Dtos.Events;
using Backend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController, Route("api/categories")]
public sealed class CategoriesController(IEventManagementService service, ICurrentUserService current) : ControllerBase
{
    [HttpGet, HasPermission(Permissions.Categories.View)] 
    public async Task<IActionResult> List(CancellationToken ct)=>Ok(await service.GetCategoriesAsync(ct));
    
    [Authorize(Roles="Admin"),HttpPost]
     public async Task<IActionResult> Create(CategoryUpsertRequest r,CancellationToken ct)=>Ok(await service.CreateCategoryAsync(r,current.GetCurrentUserId()!.Value,ct));
    
    [Authorize(Roles="Admin"),HttpPut("{id:int}")]
     public async Task<IActionResult> Update(int id,CategoryUpsertRequest r,CancellationToken ct)=>Ok(await service.UpdateCategoryAsync(id,r,current.GetCurrentUserId()!.Value,ct));
    
    [Authorize(Roles="Admin"),HttpDelete("{id:int}")]
     public async Task<IActionResult> Delete(int id,CancellationToken ct){await service.DeleteCategoryAsync(id,current.GetCurrentUserId()!.Value,ct);return NoContent();}
}
