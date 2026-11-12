namespace Backend.Api.Documentation;

[AttributeUsage(AttributeTargets.Method)]
public sealed class ApiOperationAttribute(string summary, string description) : Attribute
{
    public string Summary { get; } = summary;
    public string Description { get; } = description;
}
