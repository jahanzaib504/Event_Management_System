using Backend.Domain.Models;

namespace Backend.Infrastructure.Interfaces;

public interface IConversationRepository
{
    Task<Conversation> CreateAsync(Conversation conversation, CancellationToken cancellationToken = default);
    Task<Conversation?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Conversation> Items, int TotalCount)> GetPagedAsync(
        int userId,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task UpdateAsync(Conversation conversation, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteAsync(int id, CancellationToken cancellationToken = default);
}
