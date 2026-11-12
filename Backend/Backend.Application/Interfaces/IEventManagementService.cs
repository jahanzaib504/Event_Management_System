using Backend.Application.Dtos.Events;

namespace Backend.Application.Interfaces;

public interface IEventManagementService
{
    Task<IReadOnlyList<CategoryResponse>> GetCategoriesAsync(CancellationToken cancellationToken);
    Task<CategoryResponse> GetCategoryAsync(int id, CancellationToken cancellationToken);
    Task<CategoryResponse> CreateCategoryAsync(CategoryUpsertRequest request, int actorId, CancellationToken cancellationToken);
    Task<CategoryResponse> UpdateCategoryAsync(int id, CategoryUpsertRequest request, int actorId, CancellationToken cancellationToken);
    Task DeleteCategoryAsync(int id, int actorId, CancellationToken cancellationToken);

    Task<IReadOnlyList<EventResponse>> GetPublishedEventsAsync(string? search, int? categoryId, DateTimeOffset? from, DateTimeOffset? to, int page, int pageSize, CancellationToken cancellationToken);
    Task<EventResponse> GetPublishedEventAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<EventResponse>> GetManagedEventsAsync(int userId, bool isAdmin, CancellationToken cancellationToken);
    Task<EventResponse> GetManagedEventAsync(int id, int userId, bool isAdmin, CancellationToken cancellationToken);
    Task<EventResponse> CreateEventAsync(EventUpsertRequest request, int organizerId, CancellationToken cancellationToken);
    Task<EventResponse> UpdateEventAsync(int id, EventUpsertRequest request, int userId, bool isAdmin, CancellationToken cancellationToken);
    Task<EventResponse> UpdateEventStatusAsync(int id, string status, int userId, bool isAdmin, CancellationToken cancellationToken);
    Task DeleteEventAsync(int id, int userId, bool isAdmin, CancellationToken cancellationToken);

    Task<IReadOnlyList<TicketResponse>> GetPublishedTicketsAsync(int eventId, CancellationToken cancellationToken);
    Task<TicketResponse> GetManagedTicketAsync(int eventId, int ticketId, int userId, bool isAdmin, CancellationToken cancellationToken);
    Task<TicketResponse> CreateTicketAsync(int eventId, TicketUpsertRequest request, int userId, bool isAdmin, CancellationToken cancellationToken);
    Task<TicketResponse> UpdateTicketAsync(int eventId, int ticketId, TicketUpsertRequest request, int userId, bool isAdmin, CancellationToken cancellationToken);
    Task DeleteTicketAsync(int eventId, int ticketId, int userId, bool isAdmin, CancellationToken cancellationToken);

    Task<RegistrationResponse> CreateRegistrationAsync(CreateRegistrationRequest request, int userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<RegistrationResponse>> GetMyRegistrationsAsync(int userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<RegistrationResponse>> GetAllRegistrationsAsync(CancellationToken cancellationToken);
    Task<RegistrationResponse> GetRegistrationAsync(int id, int userId, bool isAdmin, CancellationToken cancellationToken);
    Task<RegistrationResponse> CancelRegistrationAsync(int id, int userId, bool isAdmin, CancellationToken cancellationToken);
}
