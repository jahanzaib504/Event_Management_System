using Microsoft.AspNetCore.Authorization;
using Backend.Api.Authorization;

namespace Backend.Api.Extensions;

public static class AuthorizationExtensions
{
    public static IServiceCollection AddCustomRbac(this IServiceCollection services)
    {
        // Policy is registered only once it does not change
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
        
        return services;
    }
}