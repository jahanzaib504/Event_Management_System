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

using System.ClientModel;
using System.ComponentModel;
using Backend.Domain.Models;
using Mscc.GenerativeAI;
using OpenAI;
using OpenAI.Audio;

public sealed class AgentService(
    ConversationRepository conversationRepository,
    ConversationMessageRepository conversationMessageRepository,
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
        Conversation? conversation;
        if (request.ConversationId != null)
        {
            conversation = await conversationRepository.GetByIdAsync(request.ConversationId.Value);
            if (conversation == null)
            {
                throw new InvalidOperationException("Conversation not found.");
            }
            if (conversation.UserId != currentUser.GetCurrentUserId())
            {
                throw new UnauthorizedAccessException("User does not have access to this conversation.");
            }
            
        }

        var userId = currentUser.GetCurrentUserId() ?? throw new UnauthorizedAccessException("User is not authenticated.");

        IChatClient client = new OpenAIClient(
            new ApiKeyCredential(
                configuration["ExternalApi:GroqApiKey"]
                ?? throw new InvalidOperationException("Groq API key is missing.")
            ),
            new OpenAIClientOptions
            {
                Endpoint = new Uri("https://api.groq.com/openai/v1")
            })
            .GetChatClient(
                "openai/gpt-oss-20b"
                ?? throw new InvalidOperationException("Model name is missing.")
            )
            .AsIChatClient();
        // If conversationId is null, create a new conversation and assign its ID to the request and generate title using llm
        var response = await client.GetResponseAsync(
            $"Generate a short title (3-6 words) for this prompt: {request.Message}. Return only the title, without 'Title:' or quotation marks.",
            cancellationToken: cancellationToken
        );

        string title = response.Text?.Trim() ?? "New Conversation";
        
        if (request.ConversationId == null)
        {
            conversation = await conversationRepository.CreateAsync(new Conversation
            {
                UserId = userId,
                Title = title
            });
        }

        int conversationId;


        var agent = new ChatClientAgent(
            client,
            new ChatClientAgentOptions
            {
                Name = "Event Management Assistant",
                Description = "An assistant for managing event management operations.",


                ChatOptions = new ChatOptions
                {
                    Instructions = """
                You are an event management assistant.

                When a tool execution fails:
                - Analyze the error message.
                - If a tool result has Success=false, treat the operation as failed.
                - Take a different, safe recovery action only when it can address the cause.
                - Otherwise tell the user the action could not be completed and give the reason.
                - Ask the user for additional information when needed.
                - Never claim an operation succeeded if it failed.
                - Never repeat a failed tool call with the same arguments.
                """,

                    Tools = toolRegistry.GetAvailableTools()
                }
            });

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
                        if (toolResult.Exception is not null)
                        {
                            logger.LogError(
                                toolResult.Exception,
                                "Agent tool call {ToolCallId} failed.",
                                toolResult.CallId);
                            yield return new AgentActivityEvent(
                                ConversationId: conversationId,
                                Type: "tool_failed",
                                Message: $"Tool {toolResult.CallId} failed with exception: {toolResult.Exception.Message}",
                                Status: "failed",
                                Timestamp: DateTimeOffset.UtcNow,
                                ToolName: toolResult.CallId,
                                Metadata: new { Exception = toolResult.Exception.Message });
                        }
                        else if (toolResult.Result is IAgentToolResult { Success: false } failedResult)
                        {
                            logger.LogWarning(
                                "Agent tool call {ToolCallId} returned a failure: {Message}",
                                toolResult.CallId,
                                failedResult.Message);
                            yield return new AgentActivityEvent(
                                ConversationId: conversationId,
                                Type: "tool_failed",
                                Message: failedResult.Message,
                                Status: "failed",
                                Timestamp: DateTimeOffset.UtcNow,
                                ToolName: toolResult.CallId,
                                Metadata: new { Error = failedResult.Message });
                        }
                        else
                        {
                            yield return new AgentActivityEvent(
                                ConversationId: conversationId,
                                Type: "tool_completed",
                                Message: $"Tool {toolResult.CallId} returned result: {toolResult.Result}",
                                Status: "completed",
                                Timestamp: DateTimeOffset.UtcNow,
                                ToolName: toolResult.CallId,
                                Metadata: new { Result = toolResult.Result });
                        }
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

    public async Task<string> TranscribeAudioAsync(
        AgentVoiceRequest request,
        CancellationToken cancellationToken)
    {

        if (request.VoiceData == null || request.VoiceData.Length == 0)
        {
            throw new ArgumentException("Voice data is required.", nameof(request.VoiceData));
        }
        if (request.VoiceData.Length > 10 * 1024 * 1024) // 10 MB limit
        {
            throw new ArgumentException("Voice data exceeds the maximum allowed size of 10 MB.", nameof(request.VoiceData));
        }
        if (request.VoiceData.ContentType != "audio/wav" && request.VoiceData.ContentType != "audio/mpeg")
        {
            throw new ArgumentException("Unsupported audio format. Only WAV and MP3 are supported.", nameof(request.VoiceData));
        }

        var options = new OpenAIClientOptions
        {
            Endpoint = new Uri("https://api.groq.com/openai/v1")
        };

        var credential = new ApiKeyCredential(configuration["ExternalApi:GroqApiKey"]
            ?? throw new InvalidOperationException("Groq API key is missing."));

        // 1. Speech-to-Text on Groq (Whisper)
        var sttClient = new AudioClient(
            model: "whisper-large-v3",
            credential: credential,
            options: options
        );
        using var audioStream = request.VoiceData.OpenReadStream();

        AudioTranscription transcription = await sttClient.TranscribeAudioAsync(audioStream, request.VoiceData.FileName, cancellationToken: cancellationToken);
        logger.LogInformation("Transcription result: {Transcription}", transcription.Text);

        return transcription.Text;
    }
}
