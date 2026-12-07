using System.ComponentModel;
using System.Reflection;
using Google.GenAI.Types;
using Microsoft.Extensions.AI;

namespace Backend.Application.Services;

public sealed class AgentToolRegistry(AgentApiTools apiTools)
{
    public IList<AITool> GetAvailableTools() =>
        apiTools.GetType()
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttribute<DescriptionAttribute>() is not null)
            .Select(method => (AITool)AIFunctionFactory.Create(method, apiTools))
            .ToList();
}
