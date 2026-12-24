using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Backend.Application.Dtos.Agent;
using Backend.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Mscc.GenerativeAI.Microsoft;
namespace Backend.Application.Services;

using System.ClientModel;
using System.ComponentModel;
using Backend.Application.Dtos.Conversation;
using Backend.Application.Dtos.Other;
using Backend.Application.Exceptions;
using Backend.Domain.Models;
using Backend.Infrastructure.Interfaces;
using Mscc.GenerativeAI;
using OpenAI;
using OpenAI.Audio;

public sealed class AgentService(
    IChatClient chatClient,
    AudioClient audioClient,
    ChatClientAgent chatClientAgent,
    IConversationRepository conversationRepository,
    IConversationMessageRepository conversationMessageRepository,
    ICurrentUserService currentUser,
    ILogger<AgentService> logger) : IAgentService
{
    private const int MaxAgentTurns = 6;
    private const int MaxToolCalls = 6;
    private const int MaxConversationMessages = 40;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);


    public async IAsyncEnumerable<AgentActivityEvent> ProcessAsync(
        AgentChatRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {

        var userId = currentUser.GetCurrentUserId()
            ?? throw new UnauthorizedException("User is not authenticated.");

        Conversation? conversation;
        if (request.ConversationId != null)
        {
            conversation = await conversationRepository.GetByIdAsync(
                request.ConversationId.Value,
                cancellationToken);
            if (conversation == null)
                throw new NotFoundException("Conversation was not found.");
            EnsureOwnedByCurrentUser(conversation, userId);
        }
        else
        {
            string title = await GenerateTitle(request.Message, cancellationToken);

            conversation = await conversationRepository.CreateAsync(new Conversation
            {
                UserId = userId,
                Title = title
            }, cancellationToken);
        }

        int conversationId = conversation.Id;

        await foreach (var item in RunAgentLoop(request, conversationId, cancellationToken)
            .WithCancellation(cancellationToken))
        {
            yield return item;
        }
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

        using var audioStream = request.VoiceData.OpenReadStream();

        AudioTranscription transcription = await audioClient.TranscribeAudioAsync(audioStream, request.VoiceData.FileName, cancellationToken: cancellationToken);
        logger.LogInformation("Transcription result: {Transcription}", transcription.Text);

        return transcription.Text;
    }

    private async Task<string> GenerateTitle(string message, CancellationToken cancellationToken)
    {
        var response = await chatClient.GetResponseAsync(
            $"Generate a short title (3-6 words) for this prompt: {message}. Return only the title, without 'Title:' or quotation marks.",
            cancellationToken: cancellationToken
        );

        var title = response.Text?.Trim();
        return string.IsNullOrWhiteSpace(title) ? "New Conversation" : title;
    }

    private async IAsyncEnumerable<AgentActivityEvent> RunAgentLoop(
        AgentChatRequest request,
        int conversationId,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var repoMessages = await conversationMessageRepository.GetByConversationIdAsync(
            conversationId,
            cancellationToken);
        foreach(var m  in repoMessages)
            Console.WriteLine($"Message {m.Text ?? m.Content} Role {m.Role}");
        List<ChatMessage> history = repoMessages
            .TakeLast(MaxConversationMessages)
            .Select(message => new ChatMessage(
                new ChatRole(message.Role),
                message.Text ?? message.Content))
            .ToList();
        
        // Append the message to conversation
        await conversationMessageRepository.AppendAsync(
            conversationId,
            "user",
            "",
            request.Message,
            cancellationToken);


        AgentSession session = await chatClientAgent.CreateSessionAsync();

        if (session.GetService<IList<ChatMessage>>() is { } threadMessages)
        {
             Console.WriteLine("Adding messages");
            foreach (ChatMessage message in history)
            {
               
                threadMessages.Add(message);
            }
        }
        var assistantResponse = new StringBuilder();
        await foreach (AgentResponseUpdate update in chatClientAgent.RunStreamingAsync(
            request.Message,
            session,
            cancellationToken: cancellationToken).WithCancellation(cancellationToken))
        {
            foreach (AIContent content in update.Contents)
            {
                AgentActivityEvent? agentActivityEvent = null;
                switch (content)
                {
                    case FunctionCallContent toolCall:
                        yield return agentActivityEvent = new AgentActivityEvent(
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
                            yield return agentActivityEvent = new AgentActivityEvent(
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
                            yield return agentActivityEvent = new AgentActivityEvent(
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
                            yield return agentActivityEvent = new AgentActivityEvent(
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
                        assistantResponse.Append(text.Text);
                        yield return new AgentActivityEvent(
                            ConversationId: conversationId,
                            Type: "response",
                            Message: text.Text,
                            Status: "streaming",
                            Timestamp: DateTimeOffset.UtcNow,
                            Metadata: new { append = true });
                        break;
                }
                // Storing agent activity in content
                if (agentActivityEvent is not null)
                    await conversationMessageRepository.AppendAsync(conversationId, "assistant", agentActivityEvent.Message, "", cancellationToken);
            }
        }

        if (assistantResponse.Length > 0)
        {
            await conversationMessageRepository.AppendAsync(
                conversationId,
                "assistant",
                "",
                assistantResponse.ToString(),
                cancellationToken);
        }

        yield return new AgentActivityEvent(
            ConversationId: conversationId,
            Type: "completed",
            Message: "Request completed.",
            Status: "completed",
            Timestamp: DateTimeOffset.UtcNow);

    }


    public async Task<IReadOnlyList<ConversationResponseDto>> GetConversationsAsync(
        ConversationRequestPagedDto request,
        CancellationToken cancellationToken)
    {
        var paged = await GetConversationsPagedAsync(request, cancellationToken);
        return paged.Data.ToArray();
    }

    public async Task<PagedResult<ConversationResponseDto>> GetConversationsPagedAsync(
        ConversationRequestPagedDto request,
        CancellationToken cancellationToken)
    {
        ValidatePaging(request.Page, request.PageSize);
        var userId = RequireUserId();
        var (items, totalCount) = await conversationRepository.GetPagedAsync(
            userId,
            request.Search,
            request.Page,
            request.PageSize,
            cancellationToken);

        return new PagedResult<ConversationResponseDto>(
            items.Select(MapToConversationDto).ToArray(),
            request.Page,
            request.PageSize,
            totalCount);
    }

    public async Task<ConversationResponseDto> GetConversationAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var conversation = await GetOwnedConversationAsync(id, cancellationToken);
        return MapToConversationDto(conversation);
    }

    public async Task<IReadOnlyList<ConversationMessageResponseDto>> GetConversationMessagesAsync(
        int conversationId,
        CancellationToken cancellationToken)
    {
        await GetOwnedConversationAsync(conversationId, cancellationToken);
        var messages = await conversationMessageRepository.GetByConversationIdAsync(
            conversationId,
            cancellationToken);

        return messages.Select(message => new ConversationMessageResponseDto(
            message.Id,
            message.ConversationId,
            message.Role,
            message.Seq,
            message.Content,
            message.Text,
            new DateTimeOffset(DateTime.SpecifyKind(message.CreatedAt, DateTimeKind.Utc)))).ToArray();
    }

    public async Task DeleteConversationAsync(int id, CancellationToken cancellationToken)
    {
        await GetOwnedConversationAsync(id, cancellationToken);
        if (!await conversationRepository.SoftDeleteAsync(id, cancellationToken))
            throw new NotFoundException("Conversation was not found.");
    }

    private ConversationResponseDto MapToConversationDto(Conversation c)
    {
        return new ConversationResponseDto(c.Id, c.Title);
    }

    private async Task<Conversation> GetOwnedConversationAsync(int id, CancellationToken cancellationToken)
    {
        var conversation = await conversationRepository.GetByIdAsync(id, cancellationToken);
        if (conversation is null)
            throw new NotFoundException("Conversation was not found.");

        EnsureOwnedByCurrentUser(conversation, RequireUserId());
        return conversation;
    }

    private void EnsureOwnedByCurrentUser(Conversation conversation, int userId)
    {
        if (conversation.UserId != userId)
            throw new ForbiddenException("You do not have access to this conversation.");
    }

    private int RequireUserId() =>
        currentUser.GetCurrentUserId()
        ?? throw new UnauthorizedException("User is not authenticated.");

    private static void ValidatePaging(int page, int pageSize)
    {
        if (page < 1)
            throw new BadRequestException("Page must be greater than zero.");
        if (pageSize < 1 || pageSize > 100)
            throw new BadRequestException("Page size must be between 1 and 100.");
    }
}
