
using Backend.Domain.Models;

public interface IConversationRepository
{
    Task<Conversation> CreateAsync(Conversation conversation);
    Task<Conversation?> GetByIdAsync(int id);
    Task<IEnumerable<Conversation>> GetAllAsync();
    Task UpdateAsync(Conversation conversation);
    Task DeleteAsync(int id);
}