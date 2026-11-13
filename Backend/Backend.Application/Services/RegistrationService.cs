using Backend.Application.Authorization;
using Backend.Application.Dtos.Events;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces;
using Backend.Domain.Models;
using Backend.Infrastructure.Interfaces;

namespace Backend.Application.Services;

public sealed class RegistrationService(
    IRegistrationRepository registrationRepository,
    ITicketRepository ticketRepository,
    ICurrentUserService currentUserService) : IRegistrationService
{
    public async Task<RegistrationResponse> CreateRegistrationAsync(
        CreateRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();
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

        return ToResponse(registration);
    }

    public async Task<IReadOnlyList<RegistrationResponse>> GetMyRegistrationsAsync(
        CancellationToken cancellationToken) =>
        (await registrationRepository.GetByUserIdAsync(RequireUserId(), cancellationToken))
            .Select(ToResponse)
            .ToArray();

    public async Task<IReadOnlyList<RegistrationResponse>> GetAllRegistrationsAsync(
        CancellationToken cancellationToken)
    {
        EnsurePermission(Permissions.Registrations.View);
        return (await registrationRepository.GetAllAsync(cancellationToken))
            .Select(ToResponse)
            .ToArray();
    }

    public async Task<RegistrationResponse> GetRegistrationAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var registration = await registrationRepository.GetByIdWithDetailsAsync(id, cancellationToken);
        EnsureCanAccess(registration, Permissions.Registrations.View);
        return ToResponse(registration!);
    }

    public async Task<RegistrationResponse> CancelRegistrationAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();
        var registration = await registrationRepository.GetByIdWithDetailsAsync(id, cancellationToken);
        EnsureCanAccess(registration, Permissions.Registrations.Delete);

        if (string.Equals(registration!.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
            throw new ConflictException("Registration is already cancelled.");
        if (!await registrationRepository.UpdateStatusAsync(id, "Cancelled", userId, cancellationToken))
            throw new NotFoundException("Registration was not found.");

        registration.Status = "Cancelled";
        registration.IsActive = false;
        await ticketRepository.ReleaseQuantityAsync(registration.TicketId, registration.Quantity, cancellationToken);
        return ToResponse(registration);
    }

    private void EnsureCanAccess(Registration? registration, string allScopePermission)
    {
        if (registration is null || registration.IsDeleted)
            throw new NotFoundException("Registration was not found.");
        if (!currentUserService.DoesUserHasPermission(allScopePermission) &&
            registration.UserId != RequireUserId())
            throw new ForbiddenException("You do not have access to this registration.");
    }

    private void EnsurePermission(string permission)
    {
        if (!currentUserService.DoesUserHasPermission(permission))
            throw new ForbiddenException("You do not have permission to access all registrations.");
    }

    private int RequireUserId() =>
        currentUserService.GetCurrentUserId()
        ?? throw new UnauthorizedException("User is not authenticated.");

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

    private static RegistrationResponse ToResponse(Registration registration) =>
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
