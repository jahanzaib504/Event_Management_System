namespace Backend.Infrastructure.Interfaces;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Backend.Domain.Models;

/// <summary>Persistence operations for attendee ticket registrations and orders.</summary>
public interface IRegistrationRepository
{
    // Read Operations
    Task<Registration?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Registration?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task<IEnumerable<Registration>> GetAllAsync(CancellationToken cancellationToken = default);
    
    // Collection Read Operations (User & Event Scopes)
    Task<IEnumerable<Registration>> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Registration>> GetByEventIdAsync(int eventId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Registration>> GetByTicketIdAsync(int ticketId, CancellationToken cancellationToken = default);

    // Paginated Queries (For Dashboards & Order Histories)
    Task<(IEnumerable<Registration> Items, int TotalCount)> GetPagedByUserIdAsync(
        int userId, 
        int pageNumber, 
        int pageSize, 
        CancellationToken cancellationToken = default);

    Task<(IEnumerable<Registration> Items, int TotalCount)> GetPagedByEventIdAsync(
        int eventId, 
        int pageNumber, 
        int pageSize, 
        string? status = null, 
        CancellationToken cancellationToken = default);

    // Validation & Domain Logic Checks
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> IsUserRegisteredForEventAsync(int userId, int eventId, CancellationToken cancellationToken = default);
    Task<int> GetTotalTicketsReservedForEventAsync(int eventId, CancellationToken cancellationToken = default);

    // Write Operations
    Task<Registration> AddAsync(Registration registration, CancellationToken cancellationToken = default);
    Task UpdateAsync(Registration registration, CancellationToken cancellationToken = default);
    Task SoftDeleteAsync(int id, int deletedByUserId, CancellationToken cancellationToken = default);
    
    // Lifecycle / Status Updates
    Task<bool> UpdateStatusAsync(int id, string status, int updatedByUserId, CancellationToken cancellationToken = default);
}