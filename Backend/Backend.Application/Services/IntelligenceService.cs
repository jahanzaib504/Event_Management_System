
// using Backend.Application.Interfaces;
// using Microsoft.Extensions.Configuration;
// using System.Runtime.CompilerServices;

// namespace Backend.Application.Services;

// public sealed class IntelligenceService : IIntelligenceService
// {
//     private readonly IConfiguration _configuration;

//     public IntelligenceService(IConfiguration configuration)
//     {
//         _configuration = configuration;
//     }

//     public async IAsyncEnumerable<GenerateContentResponse> GenerateStreamAsync(
//         List<Content> contents,
//         GenerateContentConfig config,
//         [EnumeratorCancellation] CancellationToken cancellationToken)
//     {
//         var apiKey = _configuration["ExternalApi:ModelApiKey"]
//             ?? throw new InvalidOperationException("Gemini API key is not configured.");
//         var modelName = _configuration["ExternalApi:ModelName"] ?? "gemini-4-hydrogen";
//         var client = new Client(apiKey: apiKey);
//         var stream = client.Models.GenerateContentStreamAsync(
//             model: modelName,
//             contents: contents,
//             config: config,
//             cancellationToken: cancellationToken);

//         await foreach (var chunk in stream.WithCancellation(cancellationToken))
//             yield return chunk;
//     }
// }
