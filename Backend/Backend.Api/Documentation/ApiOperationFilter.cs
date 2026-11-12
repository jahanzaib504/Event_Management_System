using System.Reflection;
using Backend.Api.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Backend.Api.Documentation;

public sealed class ApiOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var metadata = context.MethodInfo.GetCustomAttribute<ApiOperationAttribute>();
        if (metadata is not null)
        {
            operation.Summary = metadata.Summary;
            operation.Description = metadata.Description;
        }

        var isProtected =
            context.MethodInfo.IsDefined(typeof(AuthorizeAttribute), inherit: true) ||
            context.MethodInfo.IsDefined(typeof(HasPermissionAttribute), inherit: true) ||
            context.MethodInfo.DeclaringType?.IsDefined(typeof(AuthorizeAttribute), inherit: true) == true;

        if (isProtected)
        {
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
            });
        }
    }
}
