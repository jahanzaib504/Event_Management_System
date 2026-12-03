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
    ICurrentUserService currentUser,
    IEventService eventService,
    ITicketService ticketService,
    IUserService userService,
    ICategoryService categoryService,
    IRoleManagementService roleManagementService
    )    
{
    public IList<AITool> GetAvailableTools()
    {
            return userService
            .GetType()
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttribute<DescriptionAttribute>() is not null)
            .Select(m => (AITool)AIFunctionFactory.Create(m, userService))
            .ToList();
    }
}
