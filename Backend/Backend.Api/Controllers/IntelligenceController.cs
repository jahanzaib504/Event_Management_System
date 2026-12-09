using System.Text.Json;
using Backend.Application.Dtos.Agent;
using Backend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class IntelligenceController(IAgentService agentService) : ControllerBase
{
    private static readonly JsonSerializerOptions EventJsonOptions = new(JsonSerializerDefaults.Web);

    [HttpPost("response")]
    [Produces("text/event-stream")]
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
}
