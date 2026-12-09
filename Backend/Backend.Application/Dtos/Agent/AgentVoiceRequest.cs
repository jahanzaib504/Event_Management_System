

using Microsoft.AspNetCore.Http;

public sealed class AgentVoiceRequest
{
    public IFormFile VoiceData { get; set; } = null!;
}