using System.Data;
using Backend.Domain.Models;
using Backend.Infrastructure.Data;
using Backend.Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories;

public sealed class ConversationMessageRepository(AppDbContext appDbContext) : IConversationMessageRepository
{
    public async Task<ConversationMessage> AppendAsync(
        int conversationId,
        string role,
        string content,
        string text,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await appDbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var conversation = await appDbContext.Conversations
            .SingleOrDefaultAsync(
                item => item.Id == conversationId && !item.IsDeleted,
                cancellationToken)
            ?? throw new InvalidOperationException("Conversation not found.");

        var lastSequence = await appDbContext.ConversationMessages
            .Where(message => message.ConversationId == conversationId)
            .Select(message => (int?)message.Seq)
            .MaxAsync(cancellationToken) ?? 0;

        var message = new ConversationMessage
        {
            ConversationId = conversationId,
            Role = role,
            Seq = lastSequence + 1,
            Content = content,
            Text = text
        };
        conversation.UpdatedAt = DateTime.UtcNow;

        await appDbContext.ConversationMessages.AddAsync(message, cancellationToken);
        await appDbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return message;
    }

    public async Task<IReadOnlyList<ConversationMessage>> GetByConversationIdAsync(
        int conversationId,
        CancellationToken cancellationToken = default) =>
        await appDbContext.ConversationMessages
            .Where(message => message.ConversationId == conversationId)
            .OrderBy(message => message.Seq)
            .ToListAsync(cancellationToken);
}
