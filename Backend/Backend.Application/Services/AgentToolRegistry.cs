using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Backend.Application.Authorization;
using Backend.Application.Dtos.Events;
using Backend.Application.Dtos.Role;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces;
using Google.GenAI.Types;
using Microsoft.Extensions.AI;

namespace Backend.Application.Services;



public sealed class AgentToolRegistry(
    IEventService eventService,
    ITicketService ticketService,
    IUserService userService,
    ICategoryService categoryService,
    IRegistrationService registrationService,
    IRoleManagementService roleManagementService
    )    
{
    public IList<AITool> GetAvailableTools()
    {
        var services = new List<object> { userService, categoryService, roleManagementService,  registrationService, eventService };
        List<AITool> tools = new List<AITool>();
        foreach (var service in services)
        {
            tools.AddRange(
                service.GetType()
                    .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Where(m => m.GetCustomAttribute<DescriptionAttribute>() is not null)
                    .Select(m => (AITool)AIFunctionFactory.Create(m, service))
            );
        }
        return tools;
    }
}
