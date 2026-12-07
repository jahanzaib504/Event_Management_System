namespace Backend.Application.Services;

public interface IAgentToolResult
{
    bool Success { get; }
    string Message { get; }
}

public sealed record AgentToolResult<T>(
    bool Success,
    string Message,
    T? Data) : IAgentToolResult
{
    public static AgentToolResult<T> Succeeded(T data) =>
        new(true, "Operation completed.", data);

    public static AgentToolResult<T> Failed(string message) =>
        new(false, message, default);
}
