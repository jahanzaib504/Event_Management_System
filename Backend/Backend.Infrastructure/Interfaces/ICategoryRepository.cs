namespace Backend.Domain.Interfaces;

using Backend.Domain.Models;

public interface ICategoryRepository
{
    // Read Operations
    Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IEnumerable<Category>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<(IEnumerable<Category> Items, int TotalCount)> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<Category?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
    
    // Existence & Validation Checks
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> IsNameUniqueAsync(string name, int? excludeId = null, CancellationToken cancellationToken = default);

    // Write Operations
    Task<Category> AddAsync(Category category, CancellationToken cancellationToken = default);
    Task UpdateAsync(Category category, CancellationToken cancellationToken = default);
    Task DeleteAsync(Category category, CancellationToken cancellationToken = default);

    // Batch Operations
    Task AddRangeAsync(IEnumerable<Category> categories, CancellationToken cancellationToken = default);
    Task DeleteRangeAsync(IEnumerable<Category> categories, CancellationToken cancellationToken = default);
}