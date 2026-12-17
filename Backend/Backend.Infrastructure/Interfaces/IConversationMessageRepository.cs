using Backend.Domain.Models;

public interface IConversationMessageRepository
{
    Task<ConversationMessage> CreateAsync(ConversationMessage conversationMessage);
    Task<ConversationMessage?> GetByIdAsync(int id);
    Task<IEnumerable<ConversationMessage>> GetByConversationIdAsync(int conversationId);
    Task<IEnumerable<ConversationMessage>> GetAllAsync();
    Task UpdateAsync(ConversationMessage conversationMessage);
    Task DeleteAsync(int id);
}