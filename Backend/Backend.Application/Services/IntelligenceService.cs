
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Google.GenAI;
public class IntelligenceService : IIntelligenceService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public IntelligenceService(
        HttpClient httpClient,
        IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public async IAsyncEnumerable<string> GetResponseAsync(string prompt)
    {
        var apiKey = _configuration["ExternalApi:ModelApiKey"]
            ?? throw new InvalidOperationException("Gemini API key is missing.");

        var client = new Client(apiKey: apiKey);


        var modelName = _configuration["ExternalApi:ModelName"] ?? "gemini-4-hydrogen";

   
        var stream = client.Models.GenerateContentStreamAsync(
            model: modelName,
            contents: prompt
        );

        await foreach (var chunk in stream)
        {
            var content = chunk.Candidates?
                .FirstOrDefault()?
                .Content;

            if (content?.Parts != null)
            {
                foreach (var part in content.Parts)
                {
                    if (!string.IsNullOrEmpty(part.Text))
                    {
                        yield return part.Text;
                    }
                }
            }
        }
    }
}
