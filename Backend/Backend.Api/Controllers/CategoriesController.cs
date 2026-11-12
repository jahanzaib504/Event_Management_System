using Backend.Api.Authorization;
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
[Route("api/categories")]
[Produces("application/json")]
public sealed class CategoriesController(
    IEventManagementService service,
    ICurrentUserService current) : ControllerBase
{
    [HttpGet]
    [HasPermission(Permissions.Categories.View)]
    [ApiOperation("List categories", "Returns active event categories.")]
    [ProducesResponseType(typeof(IReadOnlyList<CategoryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IReadOnlyList<CategoryResponse>>> List(CancellationToken cancellationToken) =>
        Ok(await service.GetCategoriesAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [HasPermission(Permissions.Categories.View)]
    [ApiOperation("Get a category", "Returns an active category by its identifier.")]
    [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<CategoryResponse>> Get(int id, CancellationToken cancellationToken) =>
        Ok(await service.GetCategoryAsync(id, cancellationToken));

    [HttpPost]
    [HasPermission(Permissions.Categories.Create)]
    [ApiOperation("Create a category", "Creates an event category.")]
    [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<CategoryResponse>> Create(
        CategoryUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var category = await service.CreateCategoryAsync(request, RequireUserId(), cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = category.Id }, category);
    }

    [HttpPut("{id:int}")]
    [HasPermission(Permissions.Categories.Update)]
    [ApiOperation("Update a category", "Replaces an existing category's name and description.")]
    [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<CategoryResponse>> Update(
        int id,
        CategoryUpsertRequest request,
        CancellationToken cancellationToken) =>
        Ok(await service.UpdateCategoryAsync(id, request, RequireUserId(), cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ApiOperation("Delete a category", "Soft-deletes an event category.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await service.DeleteCategoryAsync(id, RequireUserId(), cancellationToken);
        return NoContent();
    }

    private int RequireUserId() => current.GetCurrentUserId()
        ?? throw new UnauthorizedException("Sign in is required.");
}
