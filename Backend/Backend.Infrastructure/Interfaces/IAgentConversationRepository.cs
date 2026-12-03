using Backend.Domain.Models;

namespace Backend.Infrastructure.Interfaces;

public interface IAgentConversationRepository
{
    Task<AgentConversation?> GetByIdAsync(
        Guid conversationId,
        CancellationToken cancellationToken);

    Task<AgentConversation?> GetForUserAsync(
        Guid conversationId,
        int userId,
        CancellationToken cancellationToken);

    Task SaveAsync(AgentConversation conversation, CancellationToken cancellationToken);

    Task AddAuditAsync(AgentActionAudit audit, CancellationToken cancellationToken);
}
