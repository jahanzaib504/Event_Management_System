
using Google.GenAI.Types;

namespace Backend.Application.Interfaces;

public interface IIntelligenceService
{
    IAsyncEnumerable<GenerateContentResponse> GenerateStreamAsync(
        List<Content> contents,
        GenerateContentConfig config,
        CancellationToken cancellationToken);
}