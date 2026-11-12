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

/// <summary>EF Core implementation of attendee ticket registration persistence.</summary>
public sealed class RegistrationRepository(AppDbContext db) : IRegistrationRepository
{
    // Read Operations
    public async Task<Registration?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await db.Registrations
            .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted, cancellationToken);
    }

    public async Task<Registration?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await db.Registrations
            .Include(r => r.User)
            .Include(r => r.Ticket)
                .ThenInclude(t => t.Event)
            .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted, cancellationToken);
    }

    public async Task<IEnumerable<Registration>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await db.Registrations
            .AsNoTracking()
            .Include(r => r.Ticket)
                .ThenInclude(t => t.Event)
            .Where(r => !r.IsDeleted)
            .OrderByDescending(r => r.RegistrationDate)
            .ToListAsync(cancellationToken);
    }

    // Collection Read Operations
    public async Task<IEnumerable<Registration>> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        return await db.Registrations
            .AsNoTracking()
            .Include(r => r.Ticket)
                .ThenInclude(t => t.Event)
            .Where(r => r.UserId == userId && !r.IsDeleted)
            .OrderByDescending(r => r.RegistrationDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Registration>> GetByEventIdAsync(int eventId, CancellationToken cancellationToken = default)
    {
        return await db.Registrations
            .AsNoTracking()
            .Include(r => r.User)
            .Include(r => r.Ticket)
            .Where(r => r.Ticket.EventId == eventId && !r.IsDeleted)
            .OrderByDescending(r => r.RegistrationDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Registration>> GetByTicketIdAsync(int ticketId, CancellationToken cancellationToken = default)
    {
        return await db.Registrations
            .AsNoTracking()
            .Include(r => r.User)
            .Where(r => r.TicketId == ticketId && !r.IsDeleted)
            .OrderByDescending(r => r.RegistrationDate)
            .ToListAsync(cancellationToken);
    }

    // Paginated Queries
    public async Task<(IEnumerable<Registration> Items, int TotalCount)> GetPagedByUserIdAsync(
        int userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = db.Registrations
            .AsNoTracking()
            .Include(r => r.Ticket)
                .ThenInclude(t => t.Event)
            .Where(r => r.UserId == userId && !r.IsDeleted);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(r => r.RegistrationDate)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<(IEnumerable<Registration> Items, int TotalCount)> GetPagedByEventIdAsync(
        int eventId,
        int pageNumber,
        int pageSize,
        string? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = db.Registrations
            .AsNoTracking()
            .Include(r => r.User)
            .Include(r => r.Ticket)
            .Where(r => r.Ticket.EventId == eventId && !r.IsDeleted);

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(r => r.Status.ToLower() == status.ToLower());
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(r => r.RegistrationDate)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    // Validation & Domain Logic Checks
    public async Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await db.Registrations
            .AnyAsync(r => r.Id == id && !r.IsDeleted, cancellationToken);
    }

    public async Task<bool> IsUserRegisteredForEventAsync(int userId, int eventId, CancellationToken cancellationToken = default)
    {
        return await db.Registrations
            .AnyAsync(r => r.UserId == userId 
                        && r.Ticket.EventId == eventId 
                        && !r.IsDeleted 
                        && r.IsActive 
                        && r.Status != "Cancelled", cancellationToken);
    }

    public async Task<int> GetTotalTicketsReservedForEventAsync(int eventId, CancellationToken cancellationToken = default)
    {
        return await db.Registrations
            .Where(r => r.Ticket.EventId == eventId 
                     && !r.IsDeleted 
                     && r.IsActive 
                     && r.Status != "Cancelled")
            .SumAsync(r => r.Quantity, cancellationToken);
    }

    // Write Operations
    public async Task<Registration> AddAsync(Registration registration, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        if (registration.RegistrationDate == default)
        {
            registration.RegistrationDate = now;
        }

        if (registration.CreatedAt == default)
        {
            registration.CreatedAt = now;
        }

        await db.Registrations.AddAsync(registration, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return registration;
    }

    public async Task UpdateAsync(Registration registration, CancellationToken cancellationToken = default)
    {
        registration.UpdatedAt = DateTime.UtcNow;
        db.Registrations.Update(registration);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task SoftDeleteAsync(int id, int deletedByUserId, CancellationToken cancellationToken = default)
    {
        var registration = await db.Registrations.FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted, cancellationToken);
        if (registration is null)
        {
            return;
        }

        registration.IsDeleted = true;
        registration.IsActive = false;
        registration.UpdatedBy = deletedByUserId;
        registration.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
    }

    // Lifecycle / Status Updates
    public async Task<bool> UpdateStatusAsync(int id, string status, int updatedByUserId, CancellationToken cancellationToken = default)
    {
        var updatedRows = await db.Registrations
            .Where(r => r.Id == id && !r.IsDeleted)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, status)
                .SetProperty(r => r.IsActive, !string.Equals(status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                .SetProperty(r => r.UpdatedBy, updatedByUserId)
                .SetProperty(r => r.UpdatedAt, DateTime.UtcNow), cancellationToken);

        return updatedRows > 0;
    }
}