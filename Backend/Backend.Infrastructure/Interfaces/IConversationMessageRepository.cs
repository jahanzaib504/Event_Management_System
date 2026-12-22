using Backend.Domain.Models;

namespace Backend.Infrastructure.Interfaces;

public interface IConversationMessageRepository
{
    Task<ConversationMessage> AppendAsync(
        int conversationId,
        string role,
        string content,
        string text,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ConversationMessage>> GetByConversationIdAsync(
        int conversationId,
        CancellationToken cancellationToken = default);
}
