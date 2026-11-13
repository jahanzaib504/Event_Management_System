using Backend.Application.Dtos.Events;

namespace Backend.Application.Interfaces;

public interface IEventService
{
    Task<IReadOnlyList<EventResponse>> GetPublishedEventsAsync(
        string? search,
        int? categoryId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
    Task<EventResponse> GetPublishedEventAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<EventResponse>> GetManagedEventsAsync(CancellationToken cancellationToken);
    Task<EventResponse> GetManagedEventAsync(int id, CancellationToken cancellationToken);
    Task<EventResponse> CreateEventAsync(EventUpsertRequest request, CancellationToken cancellationToken);
    Task<EventResponse> UpdateEventAsync(int id, EventUpsertRequest request, CancellationToken cancellationToken);
    Task<EventResponse> UpdateEventStatusAsync(int id, string status, CancellationToken cancellationToken);
    Task DeleteEventAsync(int id, CancellationToken cancellationToken);
}
