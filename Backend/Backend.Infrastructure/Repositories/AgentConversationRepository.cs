using Backend.Domain.Models;
using Backend.Infrastructure.Data;
using Backend.Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories;

public sealed class AgentConversationRepository(AppDbContext dbContext) : IAgentConversationRepository
{
    public Task<AgentConversation?> GetByIdAsync(
        Guid conversationId,
        CancellationToken cancellationToken) =>
        dbContext.AgentConversations
            .SingleOrDefaultAsync(conversation => conversation.Id == conversationId, cancellationToken);

    public Task<AgentConversation?> GetForUserAsync(
        Guid conversationId,
        int userId,
        CancellationToken cancellationToken) =>
        dbContext.AgentConversations
            .SingleOrDefaultAsync(
                conversation => conversation.Id == conversationId && conversation.UserId == userId,
                cancellationToken);

    public async Task SaveAsync(AgentConversation conversation, CancellationToken cancellationToken)
    {
        var existing = await dbContext.AgentConversations
            .SingleOrDefaultAsync(item => item.Id == conversation.Id, cancellationToken);

        if (existing is null)
        {
            dbContext.AgentConversations.Add(conversation);
        }
        else
        {
            existing.HistoryJson = conversation.HistoryJson;
            existing.ToolHistoryJson = conversation.ToolHistoryJson;
            existing.PendingActionJson = conversation.PendingActionJson;
            existing.UpdatedAt = conversation.UpdatedAt;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AddAuditAsync(AgentActionAudit audit, CancellationToken cancellationToken)
    {
        dbContext.AgentActionAudits.Add(audit);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
