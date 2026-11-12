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

/// <summary>EF Core implementation of event and registration persistence.</summary>
public sealed class EventRepository(AppDbContext db) : IEventRepository
{
    // Read Operations
    public async Task<Event?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await db.Events
            .FirstOrDefaultAsync(e => e.Id == id && !e.IsDeleted, cancellationToken);
    }

    public async Task<Event?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await db.Events
            .Include(e => e.Category)
            .Include(e => e.Organizer)
            .Include(e => e.Tickets)
            .FirstOrDefaultAsync(e => e.Id == id && !e.IsDeleted, cancellationToken);
    }

    public async Task<IEnumerable<Event>> GetAllActiveAsync(CancellationToken cancellationToken = default)
    {
        return await db.Events
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Organizer)
            .Include(e => e.Tickets)
            .Where(e => e.IsActive && !e.IsDeleted)
            .OrderBy(e => e.StartTime)
            .ToListAsync(cancellationToken);
    }

    public async Task<(IEnumerable<Event> Items, int TotalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        int? categoryId = null,
        int? organizerId = null,
        string? status = null,
        string? searchTerm = null,
        DateTime? startTimeFrom = null,
        DateTime? startTimeTo = null,
        bool activeOnly = false,
        CancellationToken cancellationToken = default)
    {
        var query = db.Events
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Organizer)
            .Include(e => e.Tickets)
            .Where(e => !e.IsDeleted);

        if (categoryId.HasValue)
        {
            query = query.Where(e => e.CategoryId == categoryId.Value);
        }

        if (organizerId.HasValue)
        {
            query = query.Where(e => e.OrganizerId == organizerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(e => e.Status.ToLower() == status.ToLower());
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(e => e.Title.ToLower().Contains(term) || 
                                     (e.Description != null && e.Description.ToLower().Contains(term)) || 
                                     e.Location.ToLower().Contains(term));
        }

        if (startTimeFrom.HasValue)
        {
            query = query.Where(e => e.StartTime >= startTimeFrom.Value);
        }

        if (startTimeTo.HasValue)
        {
            query = query.Where(e => e.StartTime <= startTimeTo.Value);
        }

        if (activeOnly)
        {
            query = query.Where(e => e.IsActive);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(e => e.StartTime)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<IEnumerable<Event>> GetByOrganizerIdAsync(int organizerId, CancellationToken cancellationToken = default)
    {
        return await db.Events
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Organizer)
            .Include(e => e.Tickets)
            .Where(e => e.OrganizerId == organizerId && !e.IsDeleted)
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Event>> GetByCategoryIdAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        return await db.Events
            .AsNoTracking()
            .Include(e => e.Organizer)
            .Where(e => e.CategoryId == categoryId && e.IsActive && !e.IsDeleted)
            .OrderBy(e => e.StartTime)
            .ToListAsync(cancellationToken);
    }

    // Validation & Domain Logic Checks
    public async Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await db.Events
            .AnyAsync(e => e.Id == id && !e.IsDeleted, cancellationToken);
    }

    public async Task<bool> HasConflictAsync(
        int organizerId, 
        DateTime startTime, 
        DateTime endTime, 
        int? excludeEventId = null, 
        CancellationToken cancellationToken = default)
    {
        return await db.Events
            .AnyAsync(e => e.OrganizerId == organizerId 
                        && !e.IsDeleted 
                        && (!excludeEventId.HasValue || e.Id != excludeEventId.Value)
                        && (startTime < e.EndTime && endTime > e.StartTime), 
                      cancellationToken);
    }

    // Write Operations
    public async Task<Event> AddAsync(Event @event, CancellationToken cancellationToken = default)
    {
        if (@event.CreatedAt == default)
        {
            @event.CreatedAt = DateTime.UtcNow;
        }

        await db.Events.AddAsync(@event, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return await db.Events
            .Include(item => item.Category)
            .Include(item => item.Organizer)
            .Include(item => item.Tickets)
            .SingleAsync(item => item.Id == @event.Id, cancellationToken);
    }

    public async Task UpdateAsync(Event @event, CancellationToken cancellationToken = default)
    {
        @event.UpdatedAt = DateTime.UtcNow;
        db.Events.Update(@event);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task SoftDeleteAsync(int id, int deletedByUserId, CancellationToken cancellationToken = default)
    {
        var @event = await db.Events.FirstOrDefaultAsync(e => e.Id == id && !e.IsDeleted, cancellationToken);
        if (@event is null)
        {
            return;
        }

        @event.IsDeleted = true;
        @event.IsActive = false;
        @event.UpdatedBy = deletedByUserId;
        @event.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
    }
}