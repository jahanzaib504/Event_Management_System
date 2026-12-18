using Backend.Application.Dtos.Agent;
using Backend.Application.Dtos.Conversation;
using Backend.Application.Dtos.Other;

namespace Backend.Application.Interfaces;

public interface IAgentService
{
    IAsyncEnumerable<AgentActivityEvent> ProcessAsync(
        AgentChatRequest request,
        CancellationToken cancellationToken);

    Task<string> TranscribeAudioAsync(
        AgentVoiceRequest request,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ConversationResponseDto>> GetConversationsAsync(
        ConversationRequestPagedDto request,
        CancellationToken cancellationToken);
    Task<PagedResult<ConversationResponseDto>> GetConversationsPagedAsync(
        ConversationRequestPagedDto request,
        CancellationToken cancellationToken);
    Task<ConversationResponseDto> GetConversationAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<ConversationMessageResponseDto>> GetConversationMessagesAsync(
        int conversationId,
        CancellationToken cancellationToken);
    Task DeleteConversationAsync(int id, CancellationToken cancellationToken);
}
