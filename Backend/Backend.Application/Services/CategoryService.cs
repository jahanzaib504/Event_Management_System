using System.ComponentModel;
using Backend.Application.Dtos.Events;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces;
using Backend.Domain.Interfaces;
using Backend.Domain.Models;
using Backend.Infrastructure.Interfaces;

namespace Backend.Application.Services;

public sealed class CategoryService(
    ICategoryRepository categoryRepository,
    IEventRepository eventRepository,
    ICurrentUserService currentUserService) : ICategoryService
{
    [Description("Lists all active event categories.")]
    public async Task<IReadOnlyList<CategoryResponse>> GetCategoriesAsync(CancellationToken cancellationToken) =>
        (await categoryRepository.GetAllAsync(cancellationToken))
            .Where(category => category.IsActive && !category.IsDeleted)
            .OrderBy(category => category.Name)
            .Select(ToResponse)
            .ToArray();

    [Description("Gets an active event category by its identifier.")]
    public async Task<CategoryResponse> GetCategoryAsync(
        [Description("The category identifier.")] int id,
        CancellationToken cancellationToken)
    {
        var category = await categoryRepository.GetByIdAsync(id, cancellationToken);
        if (category is null || !category.IsActive || category.IsDeleted)
            throw new NotFoundException("Category was not found.");

        return ToResponse(category);
    }

    [Description("Creates an event category.")]
    public async Task<CategoryResponse> CreateCategoryAsync(
        [Description("The category name and optional description.")] CategoryUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new BadRequestException("Category name is required.");
        if (!await categoryRepository.IsNameUniqueAsync(name, cancellationToken: cancellationToken))
            throw new ConflictException("A category with this name already exists.");

        var userId = RequireUserId();
        var category = await categoryRepository.AddAsync(new Category
        {
            Name = name,
            Description = request.Description?.Trim(),
            CreatedBy = userId,
            IsActive = true,
            IsDeleted = false
        }, cancellationToken);

        return ToResponse(category);
    }

    [Description("Updates an existing event category.")]
    public async Task<CategoryResponse> UpdateCategoryAsync(
        [Description("The category identifier.")] int id,
        [Description("The updated category name and optional description.")] CategoryUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var category = await GetActiveCategoryAsync(id, cancellationToken);
        var name = request.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new BadRequestException("Category name is required.");
        if (!await categoryRepository.IsNameUniqueAsync(name, id, cancellationToken))
            throw new ConflictException("A category with this name already exists.");

        var userId = RequireUserId();
        category.Name = name;
        category.Description = request.Description?.Trim();
        category.UpdatedAt = DateTime.UtcNow;
        category.UpdatedBy = userId;
        await categoryRepository.UpdateAsync(category, cancellationToken);
        return ToResponse(category);
    }

    [Description("Deletes an event category that is not used by any events.")]
    public async Task DeleteCategoryAsync(
        [Description("The category identifier.")] int id,
        CancellationToken cancellationToken)
    {
        var category = await GetActiveCategoryAsync(id, cancellationToken);
        var (_, eventCount) = await eventRepository.GetPagedAsync(
            1, 1, categoryId: id, cancellationToken: cancellationToken);
        if (eventCount > 0)
            throw new ConflictException("A category referenced by events cannot be deleted.");

        category.IsActive = false;
        category.IsDeleted = true;
        category.UpdatedAt = DateTime.UtcNow;
        category.UpdatedBy = RequireUserId();
        await categoryRepository.UpdateAsync(category, cancellationToken);
    }

    private int RequireUserId() =>
        currentUserService.GetCurrentUserId()
        ?? throw new UnauthorizedException("User is not authenticated.");

    private async Task<Category> GetActiveCategoryAsync(int id, CancellationToken cancellationToken)
    {
        var category = await categoryRepository.GetByIdAsync(id, cancellationToken);
        if (category is null || !category.IsActive || category.IsDeleted)
            throw new NotFoundException("Category was not found.");

        return category;
    }

    private static CategoryResponse ToResponse(Category category) =>
        new(category.Id, category.Name, category.Description);
}
