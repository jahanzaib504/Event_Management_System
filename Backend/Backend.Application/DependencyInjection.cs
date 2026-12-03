
using Backend.Application.Interfaces;
using Backend.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace Backend.Application
{
    static public class DependencyInjection
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            services.AddScoped<ICurrentUserService, CurrentUserService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<ITokenService, TokenService>();
            services.AddScoped<ICategoryService, CategoryService>();
            services.AddScoped<IEventService, EventService>();
            services.AddScoped<ITicketService, TicketService>();
            services.AddScoped<IRegistrationService, RegistrationService>();
            services.AddScoped<IRoleManagementService, RoleManagementService>();
            // services.AddScoped<IIntelligenceService, IntelligenceService>();
            services.AddScoped<AgentToolRegistry>();
            services.AddScoped<IAgentService, AgentService>();
            return services;
        }            
    }
}
