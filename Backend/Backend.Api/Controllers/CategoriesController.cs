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
[Authorize]
[Route("api/categories")]
[Produces("application/json")]
public sealed class CategoriesController(
    ICategoryService service) : ControllerBase
{
    [HttpGet]
    [HasPermission(Permissions.Categories.View)]
    [ApiOperation("List categories", "Returns active event categories.")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<CategoryResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CategoryResponse>>>> List(CancellationToken cancellationToken) =>
        Ok(ApiResponse<IReadOnlyList<CategoryResponse>>.Create(
            await service.GetCategoriesAsync(cancellationToken),
            StatusCodes.Status200OK,
            "Categories retrieved successfully."));

    [HttpGet("{id:int}")]
    [HasPermission(Permissions.Categories.View)]
    [ApiOperation("Get a category", "Returns an active category by its identifier.")]
    [ProducesResponseType(typeof(ApiResponse<CategoryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<CategoryResponse>>> Get(int id, CancellationToken cancellationToken) =>
        Ok(ApiResponse<CategoryResponse>.Create(
            await service.GetCategoryAsync(id, cancellationToken),
            StatusCodes.Status200OK,
            "Category retrieved successfully."));

    [HttpPost]
    [HasPermission(Permissions.Categories.Create)]
    [ApiOperation("Create a category", "Creates an event category.")]
    [ProducesResponseType(typeof(ApiResponse<CategoryResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<CategoryResponse>>> Create(
        CategoryUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var category = await service.CreateCategoryAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = category.Id },
            ApiResponse<CategoryResponse>.Create(category, StatusCodes.Status201Created, "Category created successfully."));
    }

    [HttpPut("{id:int}")]
    [HasPermission(Permissions.Categories.Update)]
    [ApiOperation("Update a category", "Replaces an existing category's name and description.")]
    [ProducesResponseType(typeof(ApiResponse<CategoryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<CategoryResponse>>> Update(
        int id,
        CategoryUpsertRequest request,
        CancellationToken cancellationToken) =>
        Ok(ApiResponse<CategoryResponse>.Create(
            await service.UpdateCategoryAsync(id, request, cancellationToken),
            StatusCodes.Status200OK,
            "Category updated successfully."));

    [HttpDelete("{id:int}")]
    [HasPermission(Permissions.Categories.Delete)]
    [ApiOperation("Delete a category", "Soft-deletes an event category.")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse>> Delete(int id, CancellationToken cancellationToken)
    {
        await service.DeleteCategoryAsync(id, cancellationToken);
        return Ok(ApiResponse.Create(StatusCodes.Status200OK, "Category deleted successfully."));
    }

}
