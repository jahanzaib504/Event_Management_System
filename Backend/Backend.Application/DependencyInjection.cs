
using Backend.Application.Interfaces;
using Backend.Application.Services;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenAI;
using OpenAI.Audio;
using System;
using System.ClientModel;
using System.Collections.Generic;
using System.Text;

namespace Backend.Application
{
    static public class DependencyInjection
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services,  IConfiguration configuration)
        {
            // Add llm service
            services.AddSingleton(new OpenAIClient(
            new ApiKeyCredential(
                configuration["ExternalApi:GroqApiKey"]
                ?? throw new InvalidOperationException("Groq API key is missing.")
            ),
            new OpenAIClientOptions
            {
                Endpoint = new Uri("https://api.groq.com/openai/v1")
            })
            .GetChatClient(
                "openai/gpt-oss-20b"
                ?? throw new InvalidOperationException("Model name is missing.")
            )
            .AsIChatClient());


            // Add agent
            services.AddScoped( sp =>
            new ChatClientAgent(
            sp.GetRequiredService<IChatClient>(), // Get chat client service
            new ChatClientAgentOptions
            {
                Name = "Event Management Assistant",
                Description = "An assistant for managing event management operations.",


                ChatOptions = new ChatOptions
                {
                    Instructions = """
                You are an event management assistant.

                When a tool execution fails:
                - Analyze the error message.
                - If a tool result has Success=false, treat the operation as failed.
                - Take a different, safe recovery action only when it can address the cause.
                - Otherwise tell the user the action could not be completed and give the reason.
                - Ask the user for additional information when needed.
                - Never claim an operation succeeded if it failed.
                - Never repeat a failed tool call with the same arguments.
                """,

                    Tools = sp.GetRequiredService<AgentToolRegistry>().GetAvailableTools()
                }
            })
            );

            // Add voice transcription model
            services.AddSingleton(new AudioClient(
            model: "whisper-large-v3",
            credential: new ApiKeyCredential(configuration["ExternalApi:GroqApiKey"]
            ?? throw new InvalidOperationException("Groq API key is missing.")),
            options: new OpenAIClientOptions
            {
                Endpoint = new Uri("https://api.groq.com/openai/v1")
            }
            ));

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
            services.AddHttpClient<AgentApiTools>((serviceProvider, client) =>
            {
                var baseUrl = serviceProvider.GetRequiredService<IConfiguration>()["AgentApi:BaseUrl"];
                if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri) ||
                    (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps))
                    throw new InvalidOperationException(
                        "AgentApi:BaseUrl must be configured as an absolute HTTP or HTTPS URL.");

                client.BaseAddress = new Uri(baseUri.AbsoluteUri.TrimEnd('/') + "/");
            });
            services.AddScoped<AgentToolRegistry>();
            services.AddScoped<IAgentService, AgentService>();
            return services;
        }
    }
}
