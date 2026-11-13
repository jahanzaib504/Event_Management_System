using Backend.Application.Dtos.Events;

namespace Backend.Application.Interfaces;

public interface ITicketService
{
    Task<IReadOnlyList<TicketResponse>> GetPublishedTicketsAsync(int eventId, CancellationToken cancellationToken);
    Task<TicketResponse> GetManagedTicketAsync(int eventId, int ticketId, CancellationToken cancellationToken);
    Task<TicketResponse> CreateTicketAsync(int eventId, TicketUpsertRequest request, CancellationToken cancellationToken);
    Task<TicketResponse> UpdateTicketAsync(int eventId, int ticketId, TicketUpsertRequest request, CancellationToken cancellationToken);
    Task DeleteTicketAsync(int eventId, int ticketId, CancellationToken cancellationToken);
}
