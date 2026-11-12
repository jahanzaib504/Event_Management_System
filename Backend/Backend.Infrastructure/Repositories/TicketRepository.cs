namespace Backend.Infrastructure.Repositories;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Backend.Domain.Models;
using Backend.Infrastructure.Data;
using Backend.Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;

/// <summary>EF Core implementation of ticket tier and inventory persistence.</summary>
public sealed class TicketRepository(AppDbContext db) : ITicketRepository
{
    // Read Operations
    public async Task<Ticket?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await db.Tickets
            .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted, cancellationToken);
    }

    public async Task<Ticket?> GetByIdWithEventAsync(int id, CancellationToken cancellationToken = default)
    {
        return await db.Tickets
            .Include(t => t.Event)
            .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted, cancellationToken);
    }

    public async Task<IEnumerable<Ticket>> GetByEventIdAsync(int eventId, CancellationToken cancellationToken = default)
    {
        return await db.Tickets
            .AsNoTracking()
            .Where(t => t.EventId == eventId && !t.IsDeleted)
            .OrderBy(t => t.Price)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Ticket>> GetActiveTicketsByEventIdAsync(int eventId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        return await db.Tickets
            .AsNoTracking()
            .Where(t => t.EventId == eventId 
                        && t.IsActive 
                        && !t.IsDeleted
                        && (!t.SalesStartTime.HasValue || t.SalesStartTime.Value <= now)
                        && (!t.SalesEndTime.HasValue || t.SalesEndTime.Value >= now))
            .OrderBy(t => t.Price)
            .ToListAsync(cancellationToken);
    }

    // Inventory & Validation Checks
    public async Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await db.Tickets
            .AnyAsync(t => t.Id == id && !t.IsDeleted, cancellationToken);
    }

    public async Task<bool> HasAvailableQuantityAsync(int ticketId, int requestedQuantity, CancellationToken cancellationToken = default)
    {
        return await db.Tickets
            .AnyAsync(t => t.Id == ticketId 
                        && !t.IsDeleted 
                        && t.IsActive 
                        && t.QuantityAvailable >= requestedQuantity, cancellationToken);
    }

    // Write Operations
    public async Task<Ticket> AddAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        if (ticket.CreatedAt == default)
        {
            ticket.CreatedAt = DateTime.UtcNow;
        }

        await db.Tickets.AddAsync(ticket, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return ticket;
    }

    public async Task UpdateAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        ticket.UpdatedAt = DateTime.UtcNow;
        db.Tickets.Update(ticket);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task SoftDeleteAsync(int id, int deletedByUserId, CancellationToken cancellationToken = default)
    {
        var ticket = await db.Tickets.FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted, cancellationToken);
        if (ticket is null)
        {
            return;
        }

        ticket.IsDeleted = true;
        ticket.IsActive = false;
        ticket.UpdatedBy = deletedByUserId;
        ticket.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
    }

    // Atomic Stock Operations
    public async Task<bool> ReserveQuantityAsync(int ticketId, int quantity, CancellationToken cancellationToken = default)
    {
        var updatedRows = await db.Tickets
            .Where(t => t.Id == ticketId && !t.IsDeleted && t.IsActive && t.QuantityAvailable >= quantity)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.QuantityAvailable, t => t.QuantityAvailable - quantity)
                .SetProperty(t => t.UpdatedAt, DateTime.UtcNow), cancellationToken);

        return updatedRows > 0;
    }

    public async Task ReleaseQuantityAsync(int ticketId, int quantity, CancellationToken cancellationToken = default)
    {
        await db.Tickets
            .Where(t => t.Id == ticketId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.QuantityAvailable, t => t.QuantityAvailable + quantity)
                .SetProperty(t => t.UpdatedAt, DateTime.UtcNow), cancellationToken);
    }
}