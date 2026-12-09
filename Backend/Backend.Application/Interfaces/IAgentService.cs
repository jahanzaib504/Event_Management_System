using Backend.Application.Dtos.Agent;

namespace Backend.Application.Interfaces;

public interface IAgentService
{
    IAsyncEnumerable<AgentActivityEvent> ProcessAsync(
        AgentChatRequest request,
        CancellationToken cancellationToken);

    Task<string> TranscribeAudioAsync(
        AgentVoiceRequest request,
        CancellationToken cancellationToken);
}
