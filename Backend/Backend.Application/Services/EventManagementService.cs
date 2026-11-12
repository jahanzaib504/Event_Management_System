using Backend.Application.Dtos.Events;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces;
using Backend.Domain.Models;
using Backend.Domain.Interfaces;
using Backend.Infrastructure.Interfaces;

namespace Backend.Application.Services;

public sealed class EventManagementService(
    ICategoryRepository categoryRepository,
    IEventRepository eventRepository,
    ITicketRepository ticketRepository,
    IRegistrationRepository registrationRepository) : IEventManagementService
{
    private static readonly string[] EventStatuses = ["Draft", "Published", "Cancelled", "Completed"];

    public async Task<IReadOnlyList<CategoryResponse>> GetCategoriesAsync(CancellationToken cancellationToken) =>
        (await categoryRepository.GetAllAsync(cancellationToken))
            .Where(category => category.IsActive && !category.IsDeleted)
            .OrderBy(category => category.Name)
            .Select(ToCategoryResponse)
            .ToArray();

    public async Task<CategoryResponse> GetCategoryAsync(int id, CancellationToken cancellationToken)
    {
        var category = await categoryRepository.GetByIdAsync(id, cancellationToken);
        if (category is null || !category.IsActive || category.IsDeleted)
            throw new NotFoundException("Category was not found.");

        return ToCategoryResponse(category);
    }

    public async Task<CategoryResponse> CreateCategoryAsync(
        CategoryUpsertRequest request,
        int actorId,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new BadRequestException("Category name is required.");
        if (!await categoryRepository.IsNameUniqueAsync(name, cancellationToken: cancellationToken))
            throw new ConflictException("A category with this name already exists.");

        var category = await categoryRepository.AddAsync(new Category
        {
            Name = name,
            Description = request.Description?.Trim(),
            CreatedBy = actorId,
            IsActive = true,
            IsDeleted = false
        }, cancellationToken);

        return ToCategoryResponse(category);
    }

    public async Task<CategoryResponse> UpdateCategoryAsync(
        int id,
        CategoryUpsertRequest request,
        int actorId,
        CancellationToken cancellationToken)
    {
        var category = await categoryRepository.GetByIdAsync(id, cancellationToken);
        if (category is null || !category.IsActive || category.IsDeleted)
            throw new NotFoundException("Category was not found.");

        var name = request.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new BadRequestException("Category name is required.");
        if (!await categoryRepository.IsNameUniqueAsync(name, id, cancellationToken))
            throw new ConflictException("A category with this name already exists.");

        category.Name = name;
        category.Description = request.Description?.Trim();
        category.UpdatedAt = DateTime.UtcNow;
        category.UpdatedBy = actorId;
        await categoryRepository.UpdateAsync(category, cancellationToken);
        return ToCategoryResponse(category);
    }

    public async Task DeleteCategoryAsync(int id, int actorId, CancellationToken cancellationToken)
    {
        var category = await categoryRepository.GetByIdAsync(id, cancellationToken);
        if (category is null || category.IsDeleted)
            throw new NotFoundException("Category was not found.");
        var (_, eventCount) = await eventRepository.GetPagedAsync(
            1, 1, categoryId: id, cancellationToken: cancellationToken);
        if (eventCount > 0)
            throw new ConflictException("A category referenced by events cannot be deleted.");

        category.IsActive = false;
        category.IsDeleted = true;
        category.UpdatedAt = DateTime.UtcNow;
        category.UpdatedBy = actorId;
        await categoryRepository.UpdateAsync(category, cancellationToken);
    }

    public async Task<IReadOnlyList<EventResponse>> GetPublishedEventsAsync(
        string? search,
        int? categoryId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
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

        return events
            .Select(ToEventResponse)
            .ToArray();
    }

    public async Task<EventResponse> GetPublishedEventAsync(int id, CancellationToken cancellationToken)
    {
        var @event = await eventRepository.GetByIdWithDetailsAsync(id, cancellationToken);
        if (!IsPublished(@event))
            throw new NotFoundException("Event was not found.");

        return ToEventResponse(@event!);
    }

    public async Task<IReadOnlyList<EventResponse>> GetManagedEventsAsync(
        int userId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var events = isAdmin
            ? await eventRepository.GetAllActiveAsync(cancellationToken)
            : await eventRepository.GetByOrganizerIdAsync(userId, cancellationToken);

        return events
            .Where(@event => !@event.IsDeleted)
            .OrderByDescending(@event => @event.CreatedAt)
            .Select(ToEventResponse)
            .ToArray();
    }

    public async Task<EventResponse> GetManagedEventAsync(
        int id,
        int userId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var @event = await eventRepository.GetByIdWithDetailsAsync(id, cancellationToken);
        EnsureCanManage(@event, userId, isAdmin);
        return ToEventResponse(@event!);
    }

    public async Task<EventResponse> CreateEventAsync(
        EventUpsertRequest request,
        int organizerId,
        CancellationToken cancellationToken)
    {
        ValidateEventTimes(request.StartTime, request.EndTime);
        var category = await GetActiveCategoryAsync(request.CategoryId, cancellationToken);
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

        var created = await eventRepository.AddAsync(@event, cancellationToken);
        return ToEventResponse(created);
    }

    public async Task<EventResponse> UpdateEventAsync(
        int id,
        EventUpsertRequest request,
        int userId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var @event = await GetManagedEventEntityAsync(id, userId, isAdmin, cancellationToken);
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
        return ToEventResponse(@event);
    }

    public async Task<EventResponse> UpdateEventStatusAsync(
        int id,
        string status,
        int userId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var @event = await GetManagedEventEntityAsync(id, userId, isAdmin, cancellationToken);
        var normalizedStatus = EventStatuses.FirstOrDefault(
            allowed => string.Equals(allowed, status.Trim(), StringComparison.OrdinalIgnoreCase));
        if (normalizedStatus is null)
            throw new BadRequestException("Status must be Draft, Published, Cancelled, or Completed.");

        @event.Status = normalizedStatus;
        @event.UpdatedBy = userId;
        await eventRepository.UpdateAsync(@event, cancellationToken);
        return ToEventResponse(@event);
    }

    public async Task DeleteEventAsync(
        int id,
        int userId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var @event = await GetManagedEventEntityAsync(id, userId, isAdmin, cancellationToken);
        await eventRepository.SoftDeleteAsync(@event.Id, userId, cancellationToken);
    }

    public async Task<IReadOnlyList<TicketResponse>> GetPublishedTicketsAsync(
        int eventId,
        CancellationToken cancellationToken)
    {
        var @event = await eventRepository.GetByIdAsync(eventId, cancellationToken);
        if (!IsPublished(@event))
            throw new NotFoundException("Event was not found.");

        var tickets = await ticketRepository.GetActiveTicketsByEventIdAsync(eventId, cancellationToken);
        return tickets.Select(ToTicketResponse).ToArray();
    }

    public async Task<TicketResponse> GetManagedTicketAsync(
        int eventId,
        int ticketId,
        int userId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        await GetManagedEventEntityAsync(eventId, userId, isAdmin, cancellationToken);
        var ticket = await ticketRepository.GetByIdWithEventAsync(ticketId, cancellationToken);
        if (ticket is null || ticket.EventId != eventId || ticket.IsDeleted)
            throw new NotFoundException("Ticket was not found.");

        return ToTicketResponse(ticket);
    }

    public async Task<TicketResponse> CreateTicketAsync(
        int eventId,
        TicketUpsertRequest request,
        int userId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var @event = await GetManagedEventEntityAsync(eventId, userId, isAdmin, cancellationToken);
        ValidateTicket(request);
        var ticket = await ticketRepository.AddAsync(new Ticket
        {
            EventId = @event.Id,
            Name = request.Name.Trim(),
            Price = request.Price,
            QuantityAvailable = request.QuantityAvailable,
            SalesStartTime = request.SalesStartTime?.UtcDateTime,
            SalesEndTime = request.SalesEndTime?.UtcDateTime,
            CreatedBy = userId,
            IsActive = true,
            IsDeleted = false
        }, cancellationToken);

        return ToTicketResponse(ticket);
    }

    public async Task<TicketResponse> UpdateTicketAsync(
        int eventId,
        int ticketId,
        TicketUpsertRequest request,
        int userId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        await GetManagedEventEntityAsync(eventId, userId, isAdmin, cancellationToken);
        var ticket = await ticketRepository.GetByIdWithEventAsync(ticketId, cancellationToken);
        if (ticket is null || ticket.EventId != eventId || ticket.IsDeleted)
            throw new NotFoundException("Ticket was not found.");

        ValidateTicket(request);
        ticket.Name = request.Name.Trim();
        ticket.Price = request.Price;
        ticket.QuantityAvailable = request.QuantityAvailable;
        ticket.SalesStartTime = request.SalesStartTime?.UtcDateTime;
        ticket.SalesEndTime = request.SalesEndTime?.UtcDateTime;
        ticket.UpdatedBy = userId;
        await ticketRepository.UpdateAsync(ticket, cancellationToken);
        return ToTicketResponse(ticket);
    }

    public async Task DeleteTicketAsync(
        int eventId,
        int ticketId,
        int userId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        await GetManagedEventEntityAsync(eventId, userId, isAdmin, cancellationToken);
        var ticket = await ticketRepository.GetByIdWithEventAsync(ticketId, cancellationToken);
        if (ticket is null || ticket.EventId != eventId || ticket.IsDeleted)
            throw new NotFoundException("Ticket was not found.");

        await ticketRepository.SoftDeleteAsync(ticketId, userId, cancellationToken);
    }

    public async Task<RegistrationResponse> CreateRegistrationAsync(
        CreateRegistrationRequest request,
        int userId,
        CancellationToken cancellationToken)
    {
        var ticket = await ticketRepository.GetByIdWithEventAsync(request.TicketId, cancellationToken);
        if (ticket is null || ticket.IsDeleted || !ticket.IsActive || !IsPublished(ticket.Event))
            throw new NotFoundException("Ticket was not found.");
        if (!IsWithinSalesWindow(ticket))
            throw new BadRequestException("Ticket sales are not currently open.");
        if (await registrationRepository.IsUserRegisteredForEventAsync(
            userId, ticket.EventId, cancellationToken))
            throw new ConflictException("You already have an active registration for this event.");
        if (!await ticketRepository.ReserveQuantityAsync(ticket.Id, request.Quantity, cancellationToken))
            throw new ConflictException("There are not enough tickets available.");

        var registration = await registrationRepository.AddAsync(new Registration
        {
            UserId = userId,
            TicketId = ticket.Id,
            Quantity = request.Quantity,
            TotalPrice = ticket.Price * request.Quantity,
            Status = "Confirmed",
            CreatedBy = userId,
            IsActive = true,
            IsDeleted = false,
            Ticket = ticket
        }, cancellationToken);

        return ToRegistrationResponse(registration);
    }

    public async Task<IReadOnlyList<RegistrationResponse>> GetMyRegistrationsAsync(
        int userId,
        CancellationToken cancellationToken) =>
        (await registrationRepository.GetByUserIdAsync(userId, cancellationToken))
            .Select(ToRegistrationResponse)
            .ToArray();

    public async Task<IReadOnlyList<RegistrationResponse>> GetAllRegistrationsAsync(
        CancellationToken cancellationToken) =>
        (await registrationRepository.GetAllAsync(cancellationToken))
            .Select(ToRegistrationResponse)
            .ToArray();

    public async Task<RegistrationResponse> GetRegistrationAsync(
        int id,
        int userId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var registration = await registrationRepository.GetByIdWithDetailsAsync(id, cancellationToken);
        if (registration is null || registration.IsDeleted)
            throw new NotFoundException("Registration was not found.");
        if (!isAdmin && registration.UserId != userId)
            throw new ForbiddenException("You do not have access to this registration.");

        return ToRegistrationResponse(registration);
    }

    public async Task<RegistrationResponse> CancelRegistrationAsync(
        int id,
        int userId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var registration = await registrationRepository.GetByIdWithDetailsAsync(id, cancellationToken);
        if (registration is null || registration.IsDeleted)
            throw new NotFoundException("Registration was not found.");
        if (!isAdmin && registration.UserId != userId)
            throw new ForbiddenException("You do not have access to this registration.");
        if (string.Equals(registration.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
            throw new ConflictException("Registration is already cancelled.");
        if (!await registrationRepository.UpdateStatusAsync(id, "Cancelled", userId, cancellationToken))
            throw new NotFoundException("Registration was not found.");

        registration.Status = "Cancelled";
        registration.IsActive = false;
        await ticketRepository.ReleaseQuantityAsync(registration.TicketId, registration.Quantity, cancellationToken);
        return ToRegistrationResponse(registration);
    }

    private async Task<Category> GetActiveCategoryAsync(int id, CancellationToken cancellationToken)
    {
        var category = await categoryRepository.GetByIdAsync(id, cancellationToken);
        if (category is null || !category.IsActive || category.IsDeleted)
            throw new NotFoundException("Category was not found.");

        return category;
    }

    private async Task<Event> GetManagedEventEntityAsync(
        int id,
        int userId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var @event = await eventRepository.GetByIdWithDetailsAsync(id, cancellationToken);
        EnsureCanManage(@event, userId, isAdmin);
        return @event!;
    }

    private static void EnsureCanManage(Event? @event, int userId, bool isAdmin)
    {
        if (@event is null || @event.IsDeleted)
            throw new NotFoundException("Event was not found.");
        if (!isAdmin && @event.OrganizerId != userId)
            throw new ForbiddenException("You do not have access to this event.");
    }

    private static bool IsPublished(Event? @event) =>
        @event is not null &&
        @event.IsActive &&
        !@event.IsDeleted &&
        string.Equals(@event.Status, "Published", StringComparison.OrdinalIgnoreCase);

    private static bool IsWithinSalesWindow(Ticket ticket)
    {
        var now = DateTime.UtcNow;
        return (!ticket.SalesStartTime.HasValue || ticket.SalesStartTime.Value <= now) &&
               (!ticket.SalesEndTime.HasValue || ticket.SalesEndTime.Value >= now);
    }

    private static void ValidateEventTimes(DateTimeOffset start, DateTimeOffset end)
    {
        if (start >= end)
            throw new BadRequestException("Event start time must be earlier than its end time.");
    }

    private static void ValidateTicket(TicketUpsertRequest request)
    {
        if (request.SalesStartTime.HasValue && request.SalesEndTime.HasValue &&
            request.SalesStartTime.Value >= request.SalesEndTime.Value)
            throw new BadRequestException("Ticket sales start time must be earlier than its end time.");
    }

    private static void ValidatePaging(int page, int pageSize)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
            throw new BadRequestException("Page must be positive and page size must be between 1 and 100.");
    }

    private static CategoryResponse ToCategoryResponse(Category category) =>
        new(category.Id, category.Name, category.Description);

    private static EventResponse ToEventResponse(Event @event) =>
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
                .Select(ToTicketResponse)
                .ToArray());

    private static TicketResponse ToTicketResponse(Ticket ticket) =>
        new(
            ticket.Id,
            ticket.EventId,
            ticket.Name,
            ticket.Price,
            ticket.QuantityAvailable,
            ticket.SalesStartTime.HasValue ? AsUtcOffset(ticket.SalesStartTime.Value) : null,
            ticket.SalesEndTime.HasValue ? AsUtcOffset(ticket.SalesEndTime.Value) : null);

    private static RegistrationResponse ToRegistrationResponse(Registration registration) =>
        new(
            registration.Id,
            registration.UserId,
            registration.TicketId,
            registration.Ticket.EventId,
            registration.Ticket.Event.Title,
            registration.Ticket.Name,
            registration.Quantity,
            registration.TotalPrice,
            registration.Status,
            AsUtcOffset(registration.RegistrationDate));

    private static DateTimeOffset AsUtcOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
