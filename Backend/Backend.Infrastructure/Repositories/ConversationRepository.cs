using Backend.Domain.Models;
using Backend.Infrastructure.Data;
using Backend.Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories;

public sealed class ConversationRepository(AppDbContext appDbContext) : IConversationRepository
{
    public async Task<Conversation> CreateAsync(
        Conversation conversation,
        CancellationToken cancellationToken = default)
    {
        await appDbContext.Conversations.AddAsync(conversation, cancellationToken);
        await appDbContext.SaveChangesAsync(cancellationToken);
        return conversation;
    }

    public Task<Conversation?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        appDbContext.Conversations
            .SingleOrDefaultAsync(conversation => conversation.Id == id && !conversation.IsDeleted, cancellationToken);

    public async Task<(IReadOnlyList<Conversation> Items, int TotalCount)> GetPagedAsync(
        int userId,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = appDbContext.Conversations
            .Where(conversation => conversation.UserId == userId && !conversation.IsDeleted);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.Trim();
            query = query.Where(conversation => conversation.Title.Contains(searchTerm));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(conversation => conversation.UpdatedAt)
            .ThenByDescending(conversation => conversation.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task UpdateAsync(Conversation conversation, CancellationToken cancellationToken = default)
    {
        appDbContext.Conversations.Update(conversation);
        await appDbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> SoftDeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var conversation = await appDbContext.Conversations
            .SingleOrDefaultAsync(item => item.Id == id && !item.IsDeleted, cancellationToken);
        if (conversation is null)
            return false;

        conversation.IsDeleted = true;
        conversation.DeletedAt = DateTime.UtcNow;
        await appDbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
