

using Microsoft.AspNetCore.Authorization;

namespace Backend.Api.Authorization;

public class PermissionAuthorizationHandler: AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, 
        PermissionRequirement requirement)
    {
        // Check if the authenticated user's JWT/ClaimsPrincipal contains the required permission
        var hasPermission = context.User.Claims.Any(c => 
            c.Type == "permission" && 
            c.Value == requirement.Permission);

        if (hasPermission)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}