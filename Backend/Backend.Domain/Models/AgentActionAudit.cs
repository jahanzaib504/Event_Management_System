namespace Backend.Domain.Models;

public sealed class AgentActionAudit
{
    public long Id { get; set; }
    public Guid ConversationId { get; set; }
    public int UserId { get; set; }
    public string ToolName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
