using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Backend.Application.Dtos.Agent;
using Backend.Application.Interfaces;
using Backend.Infrastructure.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Mscc.GenerativeAI.Microsoft;
namespace Backend.Application.Services;

public sealed class AgentService(
    IAgentConversationRepository conversationRepository,
    AgentToolRegistry toolRegistry,
    ICurrentUserService currentUser,
    ILogger<AgentService> logger,
    IConfiguration configuration) : IAgentService
{
    private const int MaxAgentTurns = 6;
    private const int MaxToolCalls = 6;
    private const int MaxConversationMessages = 40;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async IAsyncEnumerable<AgentActivityEvent> ProcessAsync(
        AgentChatRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var conversationId = request.ConversationId ?? Guid.NewGuid();
        var userId = currentUser.GetCurrentUserId() ?? throw new UnauthorizedAccessException("User is not authenticated.");
        IChatClient client = new GeminiChatClient(
            apiKey: configuration["ExternalApi:ModelApiKey"]
                ?? throw new InvalidOperationException("ModelApiKey is not configured."),

            model: configuration["ExternalApi:ModelName"]
                ?? throw new InvalidOperationException("ModelName is not configured.")
        );
        var agent = new ChatClientAgent(client,
        new ChatClientAgentOptions
        {
            Name = "WeatherAssistant",
            Description = "You are an AI agent that answers user queries and calls tools on user behalf",
            ChatOptions = new ChatOptions
            {
                Tools = toolRegistry.GetAvailableTools(),
            }
        }
        );

        await foreach (AgentResponseUpdate update in agent.RunStreamingAsync(
    request.Message, cancellationToken: cancellationToken).WithCancellation(cancellationToken))
        {
            foreach (AIContent content in update.Contents)
            {
                switch (content)
                {
                    case FunctionCallContent toolCall:
                        yield return new AgentActivityEvent(
                             ConversationId: conversationId,
                             Type: "tool_started",
                             Message: $"Agent called tool: {toolCall.Name} with arguments: {toolCall.Arguments}",
                             Status: "running",
                             Timestamp: DateTimeOffset.UtcNow,
                             ToolName: toolCall.Name,
                             Metadata: new { Arguments = toolCall.Arguments });
                        break;

                    case FunctionResultContent toolResult:
                        yield return new AgentActivityEvent(
                            ConversationId: conversationId,
                            Type: "tool_completed",
                            Message: $"Tool {toolResult.CallId} returned result: {toolResult.Result}",
                            Status: "completed",
                            Timestamp: DateTimeOffset.UtcNow,
                            ToolName: toolResult.CallId,
                            Metadata: new { Result = toolResult.Result });
                        break;

                    case TextContent text when !string.IsNullOrEmpty(text.Text):
                        yield return new AgentActivityEvent(
                            ConversationId: conversationId,
                            Type: "response",
                            Message: text.Text,
                            Status: "streaming",
                            Timestamp: DateTimeOffset.UtcNow,
                            Metadata: new { append = true });
                        break;
                }
            }
        }

        yield return new AgentActivityEvent(
            ConversationId: conversationId,
            Type: "completed",
            Message: "Request completed.",
            Status: "completed",
            Timestamp: DateTimeOffset.UtcNow);
    }
}
