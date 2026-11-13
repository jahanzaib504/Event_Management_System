

using Microsoft.AspNetCore.Authorization;
using Backend.Application.Authorization;

namespace Backend.Api.Authorization;

public class PermissionAuthorizationHandler: AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, 
        PermissionRequirement requirement)
    {
        // Check if the authenticated user's JWT/ClaimsPrincipal contains the required permission
        var allScopePermission = Permissions.GetAllScopePermissionFor(requirement.Permission);
        var hasPermission = context.User.Claims.Any(claim =>
            claim.Type == Permissions.ClaimType &&
            (claim.Value == requirement.Permission || claim.Value == allScopePermission));

        if (hasPermission)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}