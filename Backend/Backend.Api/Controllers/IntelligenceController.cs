using System.Text.Json;
using Backend.Application.Dtos.Agent;
using Backend.Application.Dtos.Api;
using Backend.Application.Dtos.Conversation;
using Backend.Application.Dtos.Other;
using Backend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Backend.Api.Documentation;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class IntelligenceController(IAgentService agentService) : ControllerBase
{
    private static readonly JsonSerializerOptions EventJsonOptions = new(JsonSerializerDefaults.Web);

    [HttpPost("response")]
    public async Task StreamResponse(
        [FromBody] AgentChatRequest request,
        CancellationToken cancellationToken)
    {
        Response.StatusCode = StatusCodes.Status200OK;
        Response.ContentType = "text/event-stream; charset=utf-8";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Append("X-Accel-Buffering", "no");

        await foreach (var activity in agentService.ProcessAsync(
            request, cancellationToken).WithCancellation(cancellationToken))
        {
            var data = JsonSerializer.Serialize(activity, EventJsonOptions);
            await Response.WriteAsync($"data: {data}\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }
    }
    [HttpPost("transcribe")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<string> TranscribeAudio(
        [FromForm] AgentVoiceRequest request,
        CancellationToken cancellationToken)
    {
        var text = await agentService.TranscribeAudioAsync(request, cancellationToken);
        return text;
    }
    [HttpGet("conversations/paged")]
    [ApiOperation("List conversations with paging", "Returns the signed-in user's conversations matching the optional search query.")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ConversationResponseDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<ConversationResponseDto>>>> GetConversationsPaged(
        [FromQuery] ConversationRequestPagedDto request,
        CancellationToken cancellationToken)
    {
        var response = await agentService.GetConversationsPagedAsync(request, cancellationToken);
        return Ok(ApiResponse<PagedResult<ConversationResponseDto>>.Create(
            response,
            StatusCodes.Status200OK,
            "Conversations retrieved successfully."));
    }

    [HttpGet("conversations")]
    [ApiOperation("List conversations", "Returns one page of conversations belonging to the signed-in user.")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ConversationResponseDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ConversationResponseDto>>>> GetConversations(
        [FromQuery] ConversationRequestPagedDto request,
        CancellationToken cancellationToken)
    {
        var conversations = await agentService.GetConversationsAsync(request, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<ConversationResponseDto>>.Create(
            conversations,
            StatusCodes.Status200OK,
            "Conversations retrieved successfully."));
    }

    [HttpGet("conversations/{id:int}")]
    [ApiOperation("Get a conversation", "Returns a conversation owned by the signed-in user.")]
    [ProducesResponseType(typeof(ApiResponse<ConversationResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ConversationResponseDto>>> GetConversation(
        int id,
        CancellationToken cancellationToken)
    {
        var conversation = await agentService.GetConversationAsync(id, cancellationToken);
        return Ok(ApiResponse<ConversationResponseDto>.Create(
            conversation,
            StatusCodes.Status200OK,
            "Conversation retrieved successfully."));
    }

    [HttpGet("conversations/{id:int}/messages")]
    [ApiOperation("List conversation messages", "Returns messages in sequence order for a conversation owned by the signed-in user.")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ConversationMessageResponseDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ConversationMessageResponseDto>>>> GetConversationMessages(
        int id,
        CancellationToken cancellationToken)
    {
        var messages = await agentService.GetConversationMessagesAsync(id, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<ConversationMessageResponseDto>>.Create(
            messages,
            StatusCodes.Status200OK,
            "Conversation messages retrieved successfully."));
    }

    [HttpDelete("conversations/{id:int}")]
    [ApiOperation("Delete a conversation", "Soft-deletes a conversation owned by the signed-in user.")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse>> DeleteConversation(
        int id,
        CancellationToken cancellationToken)
    {
        await agentService.DeleteConversationAsync(id, cancellationToken);
        return Ok(ApiResponse.Create(StatusCodes.Status200OK, "Conversation deleted successfully."));
    }
}
