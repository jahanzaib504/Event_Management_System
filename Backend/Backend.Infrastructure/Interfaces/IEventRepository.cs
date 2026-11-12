namespace Backend.Infrastructure.Interfaces;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Backend.Domain.Models;

/// <summary>Persistence operations for event catalog and ticket registrations.</summary>
public interface IEventRepository
{
    // Read Operations
    Task<Event?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Event?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task<IEnumerable<Event>> GetAllActiveAsync(CancellationToken cancellationToken = default);
    Task<(IEnumerable<Event> Items, int TotalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        int? categoryId = null,
        int? organizerId = null,
        string? status = null,
        string? searchTerm = null,
        DateTime? startTimeFrom = null,
        DateTime? startTimeTo = null,
        bool activeOnly = false,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<Event>> GetByOrganizerIdAsync(int organizerId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Event>> GetByCategoryIdAsync(int categoryId, CancellationToken cancellationToken = default);

    // Validation & Domain Logic Checks
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> HasConflictAsync(int organizerId, DateTime startTime, DateTime endTime, int? excludeEventId = null, CancellationToken cancellationToken = default);

    // Write Operations
    Task<Event> AddAsync(Event @event, CancellationToken cancellationToken = default);
    Task UpdateAsync(Event @event, CancellationToken cancellationToken = default);
    Task SoftDeleteAsync(int id, int deletedByUserId, CancellationToken cancellationToken = default);
}