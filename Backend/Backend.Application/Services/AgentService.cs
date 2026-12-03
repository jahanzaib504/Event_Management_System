using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Backend.Application.Dtos.Agent;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces;
using Backend.Domain.Models;
using Backend.Infrastructure.Interfaces;
using Google.GenAI.Types;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Services;

public sealed class AgentService(
    IIntelligenceService intelligenceService,
    IAgentConversationRepository conversationRepository,
    AgentToolRegistry toolRegistry,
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
        var userId = currentUser.GetCurrentUserId();
        if (!userId.HasValue)
            throw new UnauthorizedException("User is not authenticated.");

        var conversationId = request.ConversationId ?? Guid.NewGuid();
        var conversation = await conversationRepository.GetForUserAsync(
            conversationId, userId.Value, cancellationToken);
        if (conversation is null && request.ConversationId.HasValue &&
            await conversationRepository.GetByIdAsync(conversationId, cancellationToken) is not null)
            throw new NotFoundException("Conversation was not found.");

        conversation ??= new AgentConversation
        {
            Id = conversationId,
            UserId = userId.Value,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        var history = JsonSerializer.Deserialize<List<AgentConversationMessage>>(
            conversation.HistoryJson, JsonOptions)
            ?? throw new InvalidOperationException("The saved agent conversation is invalid.");
        var toolHistory = JsonSerializer.Deserialize<List<AgentToolHistoryEntry>>(
            conversation.ToolHistoryJson, JsonOptions)
            ?? throw new InvalidOperationException("The saved agent tool history is invalid.");

        if (!string.IsNullOrWhiteSpace(conversation.PendingActionJson))
        {
            await foreach (var activity in HandlePendingActionAsync(
                request.Message,
                conversation,
                history,
                toolHistory,
                conversationId,
                cancellationToken))
                yield return activity;
            yield break;
        }

        history.Add(new AgentConversationMessage("user", request.Message.Trim()));
        SaveHistory(conversation, history);
        await conversationRepository.SaveAsync(conversation, cancellationToken);

        yield return Event(conversationId, "thinking", "Understanding your request...", "running");

        var availableTools = toolRegistry.GetAvailableTools();
        var toolNames = availableTools.Select(tool => tool.Name).ToHashSet(StringComparer.Ordinal);
        var contents = history
            .Select(message => new Content
            {
                Role = message.Role == "assistant" ? "model" : "user",
                Parts = [new Part { Text = message.Content }]
            })
            .ToList();
        var modelConfig = new GenerateContentConfig
        {
            SystemInstruction = new Content
            {
                Parts =
                [
                    new Part
                    {
                        Text = "You are Gatherly's Event Management System assistant. Answer greetings, identity questions, and general questions directly and conversationally without using tools. " +
                               "When asked who or what you are, identify yourself as the Event Management System assistant. Use tools for application data and operations. " +
                               "Never claim an operation succeeded unless its tool result confirms success. Ask the user for missing required details; " +
                               "do not invent event data, identifiers, permissions, or user identity. Do not request passwords, tokens, or payment credentials. " +
                               "The authenticated user's identity and permissions are enforced by the application. Available tools are permission-filtered; " +
                               "if a requested operation is unavailable, explain that the account cannot currently perform it or that the feature is not supported. " +
                               "Creating a role creates it without permissions; never imply permissions are assigned unless a tool confirms it. " +
                               "When an operation requires confirmation, request and complete that operation separately from other tool calls."
                    }
                ]
            },
            Tools = toolRegistry.GetModelTools(availableTools).ToList()
        };
        var toolCallsProcessed = 0;
        for (var turn = 0; turn < MaxAgentTurns; turn++)
        {
            yield return Event(conversationId, "thinking", "Identifying the appropriate operation...", "running");

            var generatedParts = new List<Part>();
            var generatedText = new StringBuilder();
            var functionCalls = new List<FunctionCall>();
            Exception? generationError = null;

            await using var stream = intelligenceService.GenerateStreamAsync(
                contents, modelConfig, cancellationToken).GetAsyncEnumerator(cancellationToken);
            while (true)
            {
                bool hasChunk;
                try
                {
                    hasChunk = await stream.MoveNextAsync();
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    generationError = exception;
                    break;
                }

                if (!hasChunk)
                    break;

                foreach (var candidate in stream.Current.Candidates ?? [])
                {
                    foreach (var part in candidate.Content?.Parts ?? [])
                    {
                        if (!string.IsNullOrEmpty(part.Text))
                        {
                            generatedText.Append(part.Text);
                            generatedParts.Add(new Part { Text = part.Text });
                            yield return Event(
                                conversationId,
                                "response",
                                part.Text,
                                "streaming",
                                metadata: new { append = true });
                        }

                        if (part.FunctionCall is not null)
                        {
                            functionCalls.Add(part.FunctionCall);
                            generatedParts.Add(new Part { FunctionCall = part.FunctionCall });
                        }
                    }
                }
            }

            if (generationError is not null)
            {
                logger.LogError(generationError, "Agent model request failed for conversation {ConversationId}.", conversationId);
                var failureMessage = "I couldn't process that request right now. Please try again.";
                history.Add(new AgentConversationMessage("assistant", failureMessage));
                SaveHistory(conversation, history);
                await conversationRepository.SaveAsync(conversation, cancellationToken);
                yield return Event(conversationId, "error", failureMessage, "failed", metadata: new { resetDraft = true });
                yield return Event(conversationId, "completed", "Request failed.", "failed");
                yield break;
            }

            if (functionCalls.Count == 0)
            {
                var responseText = generatedText.ToString().Trim();
                if (responseText.Length == 0)
                {
                    const string noResponse = "I couldn't generate a response. Please try again.";
                    history.Add(new AgentConversationMessage("assistant", noResponse));
                    SaveHistory(conversation, history);
                    await conversationRepository.SaveAsync(conversation, cancellationToken);
                    yield return Event(conversationId, "error", noResponse, "failed", metadata: new { resetDraft = true });
                    yield return Event(conversationId, "completed", "Request failed.", "failed");
                    yield break;
                }

                history.Add(new AgentConversationMessage("assistant", responseText));
                SaveHistory(conversation, history);
                await conversationRepository.SaveAsync(conversation, cancellationToken);
                var asksForInput = responseText.EndsWith("?", StringComparison.Ordinal);
                yield return Event(
                    conversationId,
                    asksForInput ? "awaiting_input" : "response",
                    responseText,
                    asksForInput ? "waiting" : "completed",
                    metadata: new { replace = true });
                if (!asksForInput)
                    yield return Event(conversationId, "completed", "Request completed.", "completed");
                yield break;
            }

            contents.Add(new Content { Role = "model", Parts = generatedParts });
            var functionResponses = new List<Part>();
            if (functionCalls.Count > 1 &&
                functionCalls.Any(call => toolRegistry.Find(call.Name)?.RequiresConfirmation == true))
            {
                const string clarification =
                    "I found several operations, and at least one requires confirmation. To avoid leaving a partial task, which single operation should I do first?";
                history.Add(new AgentConversationMessage("assistant", clarification));
                SaveHistory(conversation, history);
                await conversationRepository.SaveAsync(conversation, cancellationToken);
                yield return Event(conversationId, "awaiting_input", clarification, "waiting");
                yield break;
            }

            foreach (var functionCall in functionCalls)
            {
                var toolName = functionCall.Name;
                var arguments = ToArguments(functionCall.Args);
                if (toolCallsProcessed++ >= MaxToolCalls)
                {
                    const string message = "The request exceeded the safe operation limit. Please continue in a new message.";
                    AddToolHistory(conversation, toolHistory, toolName ?? "unknown", arguments, message, "denied");
                    await conversationRepository.AddAuditAsync(
                        NewAudit(conversation, userId.Value, toolName ?? "unknown", "denied"),
                        cancellationToken);
                    await conversationRepository.SaveAsync(conversation, cancellationToken);
                    functionResponses.Add(FunctionResult(
                        toolName ?? "unknown", functionCall.Id, new { error = message }));
                    yield return Event(conversationId, "tool_failed", message, "failed", toolName);
                    continue;
                }

                var tool = toolRegistry.Find(toolName);

                if (tool is null || !toolNames.Contains(tool.Name))
                {
                    const string message = "That operation is not available for your account.";
                    AddToolHistory(conversation, toolHistory, toolName ?? "unknown", arguments, message, "denied");
                    await conversationRepository.AddAuditAsync(
                        NewAudit(conversation, userId.Value, toolName ?? "unknown", "denied"),
                        cancellationToken);
                    await conversationRepository.SaveAsync(conversation, cancellationToken);
                    yield return Event(conversationId, "tool_failed", message, "failed", toolName);
                    functionResponses.Add(FunctionResult(toolName ?? "unknown", functionCall.Id, new { error = message }));
                    continue;
                }

                string? argumentFailure = null;
                try
                {
                    toolRegistry.EnsureAuthorized(tool);
                    toolRegistry.ValidateArguments(tool, arguments);
                }
                catch (CustomException exception)
                {
                    argumentFailure = SafeApplicationError(exception);
                }

                if (argumentFailure is not null)
                {
                    AddToolHistory(conversation, toolHistory, tool.Name, arguments, argumentFailure, "denied");
                    await conversationRepository.AddAuditAsync(
                        NewAudit(conversation, userId.Value, tool.Name, "denied"),
                        cancellationToken);
                    await conversationRepository.SaveAsync(conversation, cancellationToken);
                    yield return Event(conversationId, "tool_failed", argumentFailure, "failed", tool.Name);
                    functionResponses.Add(FunctionResult(tool.Name, functionCall.Id, new { error = argumentFailure }));
                    continue;
                }

                if (tool.RequiresConfirmation)
                {
                    conversation.PendingActionJson = JsonSerializer.Serialize(
                        new AgentPendingAction(tool.Name, arguments.GetRawText()), JsonOptions);
                    AddToolHistory(
                        conversation, toolHistory, tool.Name, arguments, null, "awaiting_confirmation");
                    var confirmationPrompt = tool.Name switch
                    {
                        "create_registration" =>
                            "This will reserve the requested tickets for your account. Do you want me to proceed? Reply yes to confirm or no to cancel.",
                        "create_role" =>
                            $"This will create the custom role \"{arguments.GetProperty("name").GetString()}\" without any permissions. Do you want me to proceed? Reply yes to confirm or no to cancel.",
                        _ =>
                            "This will update the event details. Do you want me to proceed? Reply yes to confirm or no to cancel."
                    };
                    history.Add(new AgentConversationMessage("assistant", confirmationPrompt));
                    SaveHistory(conversation, history);
                    await conversationRepository.SaveAsync(conversation, cancellationToken);
                    yield return Event(conversationId, "awaiting_confirmation", confirmationPrompt, "waiting", tool.Name);
                    yield break;
                }

                yield return Event(conversationId, "tool_started", ToolActivityMessage(tool.Name), "running", tool.Name);
                object? result = null;
                string? failure = null;
                var auditStatus = "completed";

                try
                {
                    result = await toolRegistry.ExecuteAsync(tool, arguments, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (CustomException exception)
                {
                    failure = SafeApplicationError(exception);
                    auditStatus = exception.StatusCode == 403 ? "denied" : "failed";
                }
                catch (Exception exception)
                {
                    logger.LogError(
                        exception,
                        "Agent tool {ToolName} failed in conversation {ConversationId}.",
                        tool.Name,
                        conversationId);
                    failure = "The operation could not be completed. Please try again.";
                    auditStatus = "failed";
                }

                await conversationRepository.AddAuditAsync(
                    NewAudit(conversation, userId.Value, tool.Name, auditStatus),
                    cancellationToken);
                AddToolHistory(conversation, toolHistory, tool.Name, arguments, result ?? failure, auditStatus);
                await conversationRepository.SaveAsync(conversation, cancellationToken);

                if (failure is null)
                {
                    yield return Event(conversationId, "tool_completed", $"{ToolDisplayName(tool.Name)} completed.", "completed", tool.Name);
                    functionResponses.Add(FunctionResult(tool.Name, functionCall.Id, new { result }));
                }
                else
                {
                    yield return Event(conversationId, "tool_failed", failure, "failed", tool.Name);
                    functionResponses.Add(FunctionResult(tool.Name, functionCall.Id, new { error = failure }));
                }
            }

            if (conversation.PendingActionJson is not null)
                yield break;

            contents.Add(new Content { Role = "user", Parts = functionResponses });
            yield return Event(conversationId, "thinking", "Processing operation results...", "running");
        }

        const string tooManyOperations = "I couldn't safely complete every requested operation in one turn. Please tell me what you'd like to do next.";
        history.Add(new AgentConversationMessage("assistant", tooManyOperations));
        SaveHistory(conversation, history);
        await conversationRepository.SaveAsync(conversation, cancellationToken);
        yield return Event(conversationId, "response", tooManyOperations, "failed", metadata: new { replace = true });
        yield return Event(conversationId, "completed", "Request failed with remaining work.", "failed");
    }

    private async IAsyncEnumerable<AgentActivityEvent> HandlePendingActionAsync(
        string userMessage,
        AgentConversation conversation,
        List<AgentConversationMessage> history,
        List<AgentToolHistoryEntry> toolHistory,
        Guid conversationId,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var answer = userMessage.Trim();
        if (!string.Equals(answer, "yes", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(answer, "no", StringComparison.OrdinalIgnoreCase))
        {
            var pendingForReminder = JsonSerializer.Deserialize<AgentPendingAction>(
                conversation.PendingActionJson!, JsonOptions)
                ?? throw new InvalidOperationException("The saved agent confirmation is invalid.");
            var prompt = ConfirmationReminder(pendingForReminder.ToolName);
            yield return Event(conversationId, "awaiting_confirmation", prompt, "waiting");
            yield break;
        }

        history.Add(new AgentConversationMessage("user", answer));
        var pendingAction = JsonSerializer.Deserialize<AgentPendingAction>(
            conversation.PendingActionJson!, JsonOptions)
            ?? throw new InvalidOperationException("The saved agent confirmation is invalid.");

        if (string.Equals(answer, "no", StringComparison.OrdinalIgnoreCase))
        {
            AddToolHistory(
                conversation,
                toolHistory,
                pendingAction.ToolName,
                ParseArguments(pendingAction.ArgumentsJson),
                null,
                "cancelled");
            conversation.PendingActionJson = null;
            var cancelled = pendingAction.ToolName switch
            {
                "create_registration" => "Okay, I won't reserve those tickets.",
                "create_role" => "Okay, I won't create that role.",
                _ => "Okay, I won't make that event update."
            };
            history.Add(new AgentConversationMessage("assistant", cancelled));
            SaveHistory(conversation, history);
            await conversationRepository.SaveAsync(conversation, cancellationToken);
            yield return Event(conversationId, "response", cancelled, "completed", metadata: new { replace = true });
            yield return Event(
                conversationId,
                "completed",
                pendingAction.ToolName == "create_role" ? "Role creation cancelled." : "Request cancelled.",
                "completed");
            yield break;
        }

        var tool = toolRegistry.Find(pendingAction.ToolName);
        if (tool is null)
            throw new InvalidOperationException("The pending agent operation is no longer registered.");

        using var argumentsDocument = JsonDocument.Parse(pendingAction.ArgumentsJson);
        string? validationFailure = null;
        try
        {
            toolRegistry.EnsureAuthorized(tool);
            toolRegistry.ValidateArguments(tool, argumentsDocument.RootElement);
        }
        catch (CustomException exception)
        {
            validationFailure = SafeApplicationError(exception);
        }

        if (validationFailure is not null)
        {
            await conversationRepository.AddAuditAsync(
                NewAudit(conversation, conversation.UserId, tool.Name, "denied"),
                cancellationToken);
            AddToolHistory(
                conversation,
                toolHistory,
                tool.Name,
                argumentsDocument.RootElement,
                validationFailure,
                "denied");
            conversation.PendingActionJson = null;
            history.Add(new AgentConversationMessage("assistant", validationFailure));
            SaveHistory(conversation, history);
            await conversationRepository.SaveAsync(conversation, cancellationToken);
            yield return Event(conversationId, "tool_failed", validationFailure, "failed", tool.Name);
            yield return Event(conversationId, "response", validationFailure, "failed", metadata: new { replace = true });
            yield return Event(conversationId, "completed", "Request failed.", "failed");
            yield break;
        }

        yield return Event(conversationId, "tool_started", ToolActivityMessage(tool.Name), "running", tool.Name);

        object? result = null;
        string? failure = null;
        try
        {
            result = await toolRegistry.ExecuteAsync(tool, argumentsDocument.RootElement, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (CustomException exception)
        {
            failure = SafeApplicationError(exception);
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Confirmed agent tool {ToolName} failed in conversation {ConversationId}.",
                tool.Name,
                conversationId);
            failure = "The operation could not be completed. Please try again.";
        }

        await conversationRepository.AddAuditAsync(
            NewAudit(conversation, conversation.UserId, tool.Name, failure is null ? "completed" : "failed"),
            cancellationToken);
        AddToolHistory(
            conversation,
            toolHistory,
            tool.Name,
            argumentsDocument.RootElement,
            failure is null ? result : failure,
            failure is null ? "completed" : "failed");
        conversation.PendingActionJson = null;
        var response = failure is null
            ? $"{ToolDisplayName(tool.Name)} completed successfully."
            : failure;
        history.Add(new AgentConversationMessage("assistant", response));
        SaveHistory(conversation, history);
        await conversationRepository.SaveAsync(conversation, cancellationToken);

        yield return Event(
            conversationId,
            failure is null ? "tool_completed" : "tool_failed",
            failure is null ? $"{ToolDisplayName(tool.Name)} completed." : failure,
            failure is null ? "completed" : "failed",
            tool.Name);
        yield return Event(conversationId, "response", response, failure is null ? "completed" : "failed", metadata: new { replace = true });
        yield return Event(conversationId, "completed", failure is null ? "Request completed." : "Request failed.", failure is null ? "completed" : "failed");
    }

    private static JsonElement ToArguments(Dictionary<string, object>? arguments)
    {
        if (arguments is null)
            return JsonDocument.Parse("{}").RootElement.Clone();
        return JsonSerializer.SerializeToElement(arguments, JsonOptions);
    }

    private static JsonElement ParseArguments(string argumentsJson)
    {
        using var document = JsonDocument.Parse(argumentsJson);
        return document.RootElement.Clone();
    }

    private static void AddToolHistory(
        AgentConversation conversation,
        List<AgentToolHistoryEntry> history,
        string toolName,
        JsonElement arguments,
        object? result,
        string status)
    {
        history.Add(new AgentToolHistoryEntry(
            toolName,
            arguments.GetRawText(),
            result is null ? null : JsonSerializer.Serialize(result, JsonOptions),
            status,
            DateTimeOffset.UtcNow));
        if (history.Count > 50)
            history.RemoveRange(0, history.Count - 50);
        conversation.ToolHistoryJson = JsonSerializer.Serialize(history, JsonOptions);
    }

    private static Part FunctionResult(string name, string? id, object response) =>
        new()
        {
            FunctionResponse = new FunctionResponse
            {
                Name = name,
                Id = id,
                Response = new Dictionary<string, object>
                {
                    ["result"] = JsonSerializer.SerializeToElement(response, JsonOptions)
                }
            }
        };

    private static AgentActivityEvent Event(
        Guid conversationId,
        string type,
        string message,
        string status,
        string? toolName = null,
        object? metadata = null) =>
        new(conversationId, type, message, status, DateTimeOffset.UtcNow, toolName, metadata);

    private static AgentActionAudit NewAudit(
        AgentConversation conversation,
        int userId,
        string toolName,
        string status) =>
        new()
        {
            ConversationId = conversation.Id,
            UserId = userId,
            ToolName = toolName.Length <= 100 ? toolName : toolName[..100],
            Status = status,
            CreatedAt = DateTime.UtcNow
        };

    private static void SaveHistory(AgentConversation conversation, List<AgentConversationMessage> history)
    {
        if (history.Count > MaxConversationMessages)
            history.RemoveRange(0, history.Count - MaxConversationMessages);
        conversation.HistoryJson = JsonSerializer.Serialize(history, JsonOptions);
        conversation.UpdatedAt = DateTime.UtcNow;
    }

    private static string SafeApplicationError(CustomException exception) =>
        exception.StatusCode is 400 or 403 or 404 or 409
            ? exception.Message
            : "The operation could not be completed. Please try again.";

    private static string ToolActivityMessage(string toolName) =>
        toolName switch
        {
            "get_roles" => "Retrieving application roles...",
            "get_permissions" => "Retrieving available permissions...",
            "create_role" => "Creating the custom role...",
            "get_events" => "Retrieving event information...",
            "get_event" => "Retrieving event information...",
            "get_categories" => "Retrieving event categories...",
            "get_ticket" => "Retrieving ticket information...",
            "get_registration" or "get_my_registrations" => "Retrieving registration information...",
            "create_event" => "Creating your event...",
            "update_event" => "Updating your event...",
            "create_registration" => "Creating attendee registration...",
            _ => "Running the requested operation..."
        };

    private static string ToolDisplayName(string toolName) =>
        toolName switch
        {
            "get_roles" => "Role retrieval",
            "get_permissions" => "Permission retrieval",
            "create_role" => "Role creation",
            "get_events" or "get_event" => "Event retrieval",
            "get_categories" => "Category retrieval",
            "get_ticket" => "Ticket retrieval",
            "get_registration" or "get_my_registrations" => "Registration retrieval",
            "create_event" => "Event creation",
            "update_event" => "Event update",
            "create_registration" => "Registration creation",
            _ => "Operation"
        };

    private static string ConfirmationReminder(string toolName) =>
        toolName switch
        {
            "create_registration" => "Please reply yes to confirm the ticket reservation or no to cancel it.",
            "create_role" => "Please reply yes to confirm creating the role without permissions or no to cancel it.",
            _ => "Please reply yes to confirm the event update or no to cancel it."
        };
}
