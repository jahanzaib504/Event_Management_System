using Backend.Api.Authorization;
using Backend.Api.Documentation;
using Backend.Application.Authorization;
using Backend.Application.Dtos.Api;
using Backend.Application.Dtos.Role;
using Backend.Application.Interfaces;
using Backend.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class IntelligenceController(IIntelligenceService intelligenceService): ControllerBase
{
    [HttpGet("response")]
    public async Task GetResponseAsync([FromQuery] string prompt)
    {
             Response.StatusCode = StatusCodes.Status200OK;
        Response.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Append("X-Accel-Buffering", "no");

        await foreach (var chunk in intelligenceService.GetResponseAsync(
            prompt))
        {
            var data = System.Text.Json.JsonSerializer.Serialize(chunk);

            await Response.WriteAsync($"data: {data}\n\n");
            await Response.Body.FlushAsync();
        }

        await Response.WriteAsync("data: [DONE]\n\n");
        await Response.Body.FlushAsync();
    }
}