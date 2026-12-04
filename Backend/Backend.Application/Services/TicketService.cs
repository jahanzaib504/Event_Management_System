using System.ComponentModel;
using Backend.Application.Authorization;
using Backend.Application.Dtos.Events;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces;
using Backend.Domain.Models;
using Backend.Infrastructure.Interfaces;

namespace Backend.Application.Services;

public sealed class TicketService(
    IEventRepository eventRepository,
    ITicketRepository ticketRepository,
    ICurrentUserService currentUserService) : ITicketService
{
    [Description("Lists active tickets for a published event.")]
    public async Task<IReadOnlyList<TicketResponse>> GetPublishedTicketsAsync(
        [Description("The event identifier.")] int eventId,
        CancellationToken cancellationToken)
    {
        var @event = await eventRepository.GetByIdAsync(eventId, cancellationToken);
        if (@event is null ||
            !@event.IsActive ||
            @event.IsDeleted ||
            !string.Equals(@event.Status, "Published", StringComparison.OrdinalIgnoreCase))
            throw new NotFoundException("Event was not found.");

        var tickets = await ticketRepository.GetActiveTicketsByEventIdAsync(eventId, cancellationToken);
        return tickets.Select(ToResponse).ToArray();
    }

    [Description("Gets a ticket for an event the current user is allowed to manage.")]
    public async Task<TicketResponse> GetManagedTicketAsync(
        [Description("The event identifier.")] int eventId,
        [Description("The ticket identifier.")] int ticketId,
        CancellationToken cancellationToken)
    {
        await GetManagedEventAsync(eventId, Permissions.Tickets.View, cancellationToken);
        var ticket = await ticketRepository.GetByIdWithEventAsync(ticketId, cancellationToken);
        if (ticket is null || ticket.EventId != eventId || ticket.IsDeleted)
            throw new NotFoundException("Ticket was not found.");

        return ToResponse(ticket);
    }

    [Description("Creates a ticket for an event the current user is allowed to manage.")]
    public async Task<TicketResponse> CreateTicketAsync(
        [Description("The event identifier.")] int eventId,
        [Description("The ticket name, price, quantity, and optional sales dates.")] TicketUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var @event = await GetManagedEventAsync(eventId, Permissions.Events.Update, cancellationToken);
        ValidateTicket(request);
        var userId = RequireUserId();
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

        return ToResponse(ticket);
    }

    [Description("Updates a ticket for an event the current user is allowed to manage.")]
    public async Task<TicketResponse> UpdateTicketAsync(
        [Description("The event identifier.")] int eventId,
        [Description("The ticket identifier.")] int ticketId,
        [Description("The updated ticket name, price, quantity, and optional sales dates.")] TicketUpsertRequest request,
        CancellationToken cancellationToken)
    {
        await GetManagedEventAsync(eventId, Permissions.Tickets.Update, cancellationToken);
        var ticket = await GetTicketForEventAsync(eventId, ticketId, cancellationToken);
        ValidateTicket(request);
        ticket.Name = request.Name.Trim();
        ticket.Price = request.Price;
        ticket.QuantityAvailable = request.QuantityAvailable;
        ticket.SalesStartTime = request.SalesStartTime?.UtcDateTime;
        ticket.SalesEndTime = request.SalesEndTime?.UtcDateTime;
        ticket.UpdatedBy = RequireUserId();
        await ticketRepository.UpdateAsync(ticket, cancellationToken);
        return ToResponse(ticket);
    }

    [Description("Soft-deletes a ticket from an event the current user is allowed to manage.")]
    public async Task DeleteTicketAsync(
        [Description("The event identifier.")] int eventId,
        [Description("The ticket identifier.")] int ticketId,
        CancellationToken cancellationToken)
    {
        await GetManagedEventAsync(eventId, Permissions.Tickets.Delete, cancellationToken);
        await GetTicketForEventAsync(eventId, ticketId, cancellationToken);
        await ticketRepository.SoftDeleteAsync(ticketId, RequireUserId(), cancellationToken);
    }

    private async Task<Event> GetManagedEventAsync(
        int eventId,
        string allScopePermission,
        CancellationToken cancellationToken)
    {
        var @event = await eventRepository.GetByIdWithDetailsAsync(eventId, cancellationToken);
        if (@event is null || @event.IsDeleted)
            throw new NotFoundException("Event was not found.");
        if (!currentUserService.DoesUserHasPermission(allScopePermission) &&
            @event.OrganizerId != RequireUserId())
            throw new ForbiddenException("You do not have access to this event.");

        return @event;
    }

    private async Task<Ticket> GetTicketForEventAsync(
        int eventId,
        int ticketId,
        CancellationToken cancellationToken)
    {
        var ticket = await ticketRepository.GetByIdWithEventAsync(ticketId, cancellationToken);
        if (ticket is null || ticket.EventId != eventId || ticket.IsDeleted)
            throw new NotFoundException("Ticket was not found.");

        return ticket;
    }

    private int RequireUserId() =>
        currentUserService.GetCurrentUserId()
        ?? throw new UnauthorizedException("User is not authenticated.");

    private static void ValidateTicket(TicketUpsertRequest request)
    {
        if (request.SalesStartTime.HasValue && request.SalesEndTime.HasValue &&
            request.SalesStartTime.Value >= request.SalesEndTime.Value)
            throw new BadRequestException("Ticket sales start time must be earlier than its end time.");
    }

    private static TicketResponse ToResponse(Ticket ticket) =>
        new(
            ticket.Id,
            ticket.EventId,
            ticket.Name,
            ticket.Price,
            ticket.QuantityAvailable,
            ticket.SalesStartTime.HasValue ? AsUtcOffset(ticket.SalesStartTime.Value) : null,
            ticket.SalesEndTime.HasValue ? AsUtcOffset(ticket.SalesEndTime.Value) : null);

    private static DateTimeOffset AsUtcOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
