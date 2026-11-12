namespace Backend.Infrastructure.Interfaces;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Backend.Domain.Models;

/// <summary>Persistence operations for event ticket tiers and inventory availability.</summary>
public interface ITicketRepository
{
    // Read Operations
    Task<Ticket?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Ticket?> GetByIdWithEventAsync(int id, CancellationToken cancellationToken = default);
    Task<IEnumerable<Ticket>> GetByEventIdAsync(int eventId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Ticket>> GetActiveTicketsByEventIdAsync(int eventId, CancellationToken cancellationToken = default);

    // Inventory & Validation Checks
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> HasAvailableQuantityAsync(int ticketId, int requestedQuantity, CancellationToken cancellationToken = default);

    // Write Operations
    Task<Ticket> AddAsync(Ticket ticket, CancellationToken cancellationToken = default);
    Task UpdateAsync(Ticket ticket, CancellationToken cancellationToken = default);
    Task SoftDeleteAsync(int id, int deletedByUserId, CancellationToken cancellationToken = default);

    // Atomic Stock Operations
    Task<bool> ReserveQuantityAsync(int ticketId, int quantity, CancellationToken cancellationToken = default);
    Task ReleaseQuantityAsync(int ticketId, int quantity, CancellationToken cancellationToken = default);
}