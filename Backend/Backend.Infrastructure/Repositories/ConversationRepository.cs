

using Backend.Domain.Models;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public class ConversationRepository(AppDbContext appDbContext) : IConversationRepository
{


    public async Task<Conversation> CreateAsync(Conversation conversation)
    {
        appDbContext.Conversations.Add(conversation);
        await appDbContext.SaveChangesAsync();
        return conversation;
    }

    public async Task<Conversation?> GetByIdAsync(int id)
    {
        return await appDbContext.Conversations.FindAsync(id);
    }

    public async Task<IEnumerable<Conversation>> GetAllAsync()
    {
        return await appDbContext.Conversations.ToListAsync();
    }

    public async Task UpdateAsync(Conversation conversation)
    {
        appDbContext.Conversations.Update(conversation);
        await appDbContext.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var conversation = await appDbContext.Conversations.FindAsync(id);
        if (conversation != null)
        {
            appDbContext.Conversations.Remove(conversation);
            await appDbContext.SaveChangesAsync();
        }
    }
}