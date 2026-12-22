
namespace Backend.Application.Dtos.Conversation;

/// <summary>Conversation details shown to the signed-in user.</summary>
public sealed record ConversationResponseDto(int Id, string Title);

/// <summary>Query parameters for listing conversations.</summary>
public sealed record ConversationRequestPagedDto(string? Search = null, int Page = 1, int PageSize = 20);

/// <summary>A message in a conversation.</summary>
public sealed record ConversationMessageResponseDto(
    long Id,
    int ConversationId,
    string Role,
    int Sequence,
    string Content,
    string Text,
    DateTimeOffset CreatedAt);