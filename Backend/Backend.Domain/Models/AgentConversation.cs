namespace Backend.Domain.Models;

public sealed class AgentConversation
{
    public Guid Id { get; set; }
    public int UserId { get; set; }
    public string HistoryJson { get; set; } = "[]";
    public string ToolHistoryJson { get; set; } = "[]";
    public string? PendingActionJson { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
