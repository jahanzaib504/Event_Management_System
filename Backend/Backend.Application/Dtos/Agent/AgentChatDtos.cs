using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Dtos.Agent;

public sealed record AgentChatRequest
{
    [Required, StringLength(4000, MinimumLength = 1)]
    public required string Message { get; init; }

    public Guid? ConversationId { get; init; }
}

public sealed record AgentActivityEvent(
    Guid ConversationId,
    string Type,
    string Message,
    string Status,
    DateTimeOffset Timestamp,
    string? ToolName = null,
    object? Metadata = null);

public sealed record AgentConversationMessage(string Role, string Content);

public sealed record AgentPendingAction(string ToolName, string ArgumentsJson);

public sealed record AgentToolHistoryEntry(
    string ToolName,
    string ArgumentsJson,
    string? ResultJson,
    string Status,
    DateTimeOffset Timestamp);
