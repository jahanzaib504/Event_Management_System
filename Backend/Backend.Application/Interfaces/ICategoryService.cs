using Backend.Application.Dtos.Events;

namespace Backend.Application.Interfaces;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryResponse>> GetCategoriesAsync(CancellationToken cancellationToken);
    Task<CategoryResponse> GetCategoryAsync(int id, CancellationToken cancellationToken);
    Task<CategoryResponse> CreateCategoryAsync(CategoryUpsertRequest request, CancellationToken cancellationToken);
    Task<CategoryResponse> UpdateCategoryAsync(int id, CategoryUpsertRequest request, CancellationToken cancellationToken);
    Task DeleteCategoryAsync(int id, CancellationToken cancellationToken);
}
