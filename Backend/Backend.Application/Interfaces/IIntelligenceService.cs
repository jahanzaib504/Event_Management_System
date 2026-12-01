
public interface IIntelligenceService
{
    IAsyncEnumerable<string> GetResponseAsync(string prompt);
}