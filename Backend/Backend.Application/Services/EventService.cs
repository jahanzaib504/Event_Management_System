using System.ComponentModel;
using Backend.Application.Authorization;
using Backend.Application.Dtos.Events;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces;
using Backend.Domain.Interfaces;
using Backend.Domain.Models;
using Backend.Infrastructure.Interfaces;

namespace Backend.Application.Services;

public sealed class EventService(
    ICategoryRepository categoryRepository,
    IEventRepository eventRepository,
    ICurrentUserService currentUserService) : IEventService
{
    private static readonly string[] EventStatuses = ["Draft", "Published", "Cancelled", "Completed"];

    [Description("Lists published events with optional search, category, date-range, and pagination filters.")]
    public async Task<IReadOnlyList<EventResponse>> GetPublishedEventsAsync(
        [Description("Optional text to search in event details.")] string? search,
        [Description("Optional category identifier to filter by.")] int? categoryId,
        [Description("Optional inclusive start of the event date range.")] DateTimeOffset? from,
        [Description("Optional inclusive end of the event date range.")] DateTimeOffset? to,
        [Description("The page number, starting at 1.")] int page,
        [Description("The number of events per page, up to 100.")] int pageSize,
        CancellationToken cancellationToken)
    {
        ValidatePaging(page, pageSize);
        if (from.HasValue && to.HasValue && from > to)
            throw new BadRequestException("The start of the date range must be earlier than its end.");

        var (events, _) = await eventRepository.GetPagedAsync(
            page,
            pageSize,
            categoryId: categoryId,
            status: "Published",
            searchTerm: search,
            startTimeFrom: from?.UtcDateTime,
            startTimeTo: to?.UtcDateTime,
            activeOnly: true,
            cancellationToken: cancellationToken);

        return events.Select(ToResponse).ToArray();
    }

    [Description("Gets a published event and its ticket details by identifier.")]
    public async Task<EventResponse> GetPublishedEventAsync(
        [Description("The event identifier.")] int id,
        CancellationToken cancellationToken)
    {
        var @event = await eventRepository.GetByIdWithDetailsAsync(id, cancellationToken);
        if (!IsPublished(@event))
            throw new NotFoundException("Event was not found.");

        return ToResponse(@event!);
    }

    [Description("Lists events the current user is allowed to manage.")]
    public async Task<IReadOnlyList<EventResponse>> GetManagedEventsAsync(CancellationToken cancellationToken)
    {
        var canViewAll = currentUserService.DoesUserHasPermission(Permissions.Events.View);
        var events = canViewAll
            ? await eventRepository.GetAllActiveAsync(cancellationToken)
            : await eventRepository.GetByOrganizerIdAsync(RequireUserId(), cancellationToken);

        return events
            .Where(@event => !@event.IsDeleted)
            .OrderByDescending(@event => @event.CreatedAt)
            .Select(ToResponse)
            .ToArray();
    }

    [Description("Gets an event the current user is allowed to manage.")]
    public async Task<EventResponse> GetManagedEventAsync(
        [Description("The event identifier.")] int id,
        CancellationToken cancellationToken)
    {
        var @event = await eventRepository.GetByIdWithDetailsAsync(id, cancellationToken);
        EnsureCanManage(@event, Permissions.Events.View);
        return ToResponse(@event!);
    }

    [Description("Creates a draft event for the current organizer.")]
    public async Task<EventResponse> CreateEventAsync(
        [Description("The event title, description, location, category, and schedule.")] EventUpsertRequest request,
        CancellationToken cancellationToken)
    {
        ValidateEventTimes(request.StartTime, request.EndTime);
        var category = await GetActiveCategoryAsync(request.CategoryId, cancellationToken);
        var organizerId = RequireUserId();
        if (await eventRepository.HasConflictAsync(
            organizerId,
            request.StartTime.UtcDateTime,
            request.EndTime.UtcDateTime,
            cancellationToken: cancellationToken))
            throw new ConflictException("This event overlaps another event managed by the organizer.");

        var @event = new Event
        {
            OrganizerId = organizerId,
            CategoryId = category.Id,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            Location = request.Location.Trim(),
            StartTime = request.StartTime.UtcDateTime,
            EndTime = request.EndTime.UtcDateTime,
            Status = "Draft",
            CreatedBy = organizerId,
            IsActive = true,
            IsDeleted = false,
            Category = category
        };

        return ToResponse(await eventRepository.AddAsync(@event, cancellationToken));
    }

    [Description("Updates an event the current user is allowed to manage.")]
    public async Task<EventResponse> UpdateEventAsync(
        [Description("The event identifier.")] int id,
        [Description("The updated event details and schedule.")] EventUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();
        var @event = await GetManagedEventEntityAsync(id, Permissions.Events.Update, cancellationToken);
        ValidateEventTimes(request.StartTime, request.EndTime);
        var category = await GetActiveCategoryAsync(request.CategoryId, cancellationToken);
        if (await eventRepository.HasConflictAsync(
            @event.OrganizerId,
            request.StartTime.UtcDateTime,
            request.EndTime.UtcDateTime,
            id,
            cancellationToken))
            throw new ConflictException("This event overlaps another event managed by the organizer.");

        @event.CategoryId = category.Id;
        @event.Category = category;
        @event.Title = request.Title.Trim();
        @event.Description = request.Description?.Trim();
        @event.Location = request.Location.Trim();
        @event.StartTime = request.StartTime.UtcDateTime;
        @event.EndTime = request.EndTime.UtcDateTime;
        @event.UpdatedBy = userId;
        await eventRepository.UpdateAsync(@event, cancellationToken);
        return ToResponse(@event);
    }

    [Description("Changes a managed event's status to Draft, Published, Cancelled, or Completed.")]
    public async Task<EventResponse> UpdateEventStatusAsync(
        [Description("The event identifier.")] int id,
        [Description("The new event status.")] string status,
        CancellationToken cancellationToken)
    {
        var @event = await GetManagedEventEntityAsync(id, Permissions.Events.Update, cancellationToken);
        var normalizedStatus = EventStatuses.FirstOrDefault(
            allowed => string.Equals(allowed, status.Trim(), StringComparison.OrdinalIgnoreCase));
        if (normalizedStatus is null)
            throw new BadRequestException("Status must be Draft, Published, Cancelled, or Completed.");

        @event.Status = normalizedStatus;
        @event.UpdatedBy = RequireUserId();
        await eventRepository.UpdateAsync(@event, cancellationToken);
        return ToResponse(@event);
    }

    [Description("Soft-deletes an event the current user is allowed to manage.")]
    public async Task DeleteEventAsync(
        [Description("The event identifier.")] int id,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();
        var @event = await GetManagedEventEntityAsync(id, Permissions.Events.Delete, cancellationToken);
        await eventRepository.SoftDeleteAsync(@event.Id, userId, cancellationToken);
    }

    private int RequireUserId() =>
        currentUserService.GetCurrentUserId()
        ?? throw new UnauthorizedException("User is not authenticated.");

    private async Task<Event> GetManagedEventEntityAsync(
        int id,
        string allScopePermission,
        CancellationToken cancellationToken)
    {
        var @event = await eventRepository.GetByIdWithDetailsAsync(id, cancellationToken);
        EnsureCanManage(@event, allScopePermission);
        return @event!;
    }

    private void EnsureCanManage(Event? @event, string allScopePermission)
    {
        if (@event is null || @event.IsDeleted)
            throw new NotFoundException("Event was not found.");
        if (!currentUserService.DoesUserHasPermission(allScopePermission) &&
            @event.OrganizerId != RequireUserId())
            throw new ForbiddenException("You do not have access to this event.");
    }

    private async Task<Category> GetActiveCategoryAsync(int id, CancellationToken cancellationToken)
    {
        var category = await categoryRepository.GetByIdAsync(id, cancellationToken);
        if (category is null || !category.IsActive || category.IsDeleted)
            throw new NotFoundException("Category was not found.");

        return category;
    }

    private static bool IsPublished(Event? @event) =>
        @event is not null &&
        @event.IsActive &&
        !@event.IsDeleted &&
        string.Equals(@event.Status, "Published", StringComparison.OrdinalIgnoreCase);

    private static void ValidateEventTimes(DateTimeOffset start, DateTimeOffset end)
    {
        if (start >= end)
            throw new BadRequestException("Event start time must be earlier than its end time.");
    }

    private static void ValidatePaging(int page, int pageSize)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
            throw new BadRequestException("Page must be positive and page size must be between 1 and 100.");
    }

    private static EventResponse ToResponse(Event @event) =>
        new(
            @event.Id,
            @event.OrganizerId,
            @event.Organizer?.FullName ?? string.Empty,
            @event.CategoryId,
            @event.Category?.Name ?? string.Empty,
            @event.Title,
            @event.Description,
            @event.Location,
            AsUtcOffset(@event.StartTime),
            AsUtcOffset(@event.EndTime),
            @event.Status,
            @event.Tickets
                .Where(ticket => !ticket.IsDeleted && ticket.IsActive)
                .Select(ticket => new TicketResponse(
                    ticket.Id,
                    ticket.EventId,
                    ticket.Name,
                    ticket.Price,
                    ticket.QuantityAvailable,
                    ticket.SalesStartTime.HasValue ? AsUtcOffset(ticket.SalesStartTime.Value) : null,
                    ticket.SalesEndTime.HasValue ? AsUtcOffset(ticket.SalesEndTime.Value) : null))
                .ToArray());

    private static DateTimeOffset AsUtcOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
