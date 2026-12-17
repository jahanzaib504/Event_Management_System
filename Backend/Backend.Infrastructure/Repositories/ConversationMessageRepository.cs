
using Backend.Domain.Models;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public class ConversationMessageRepository(AppDbContext appDbContext) : IConversationMessageRepository
{

    public async Task<ConversationMessage> CreateAsync(ConversationMessage conversationMessage)
    {
        appDbContext.ConversationMessages.Add(conversationMessage);
        await appDbContext.SaveChangesAsync();
        return conversationMessage;
    }

    public async Task<ConversationMessage?> GetByIdAsync(int id)
    {
        return await appDbContext.ConversationMessages.FindAsync(id);
    }
    public async Task<IEnumerable<ConversationMessage>> GetByConversationIdAsync(int conversationId)
    {
        return await appDbContext.ConversationMessages.Where(t=>t.ConversationId==conversationId).ToListAsync();
    }
    public async Task<IEnumerable<ConversationMessage>> GetAllAsync()
    {
        return await appDbContext.ConversationMessages.ToListAsync();
    }

    public async Task UpdateAsync(ConversationMessage conversationMessage)
    {
        appDbContext.ConversationMessages.Update(conversationMessage);
        await appDbContext.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var conversationMessage = await appDbContext.ConversationMessages.FindAsync(id);
        if (conversationMessage != null)
        {
            appDbContext.ConversationMessages.Remove(conversationMessage);
            await appDbContext.SaveChangesAsync();
        }
    }
}