using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using Backend.Application.Authorization;
using Backend.Application.Dtos.Events;
using Backend.Application.Dtos.Role;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces;
using Google.GenAI.Types;

namespace Backend.Application.Services;

internal sealed record AgentToolDefinition(
    string Name,
    string Description,
    string? Permission,
    string? RequiredRole,
    bool RequiresConfirmation,
    string DeclarationJson,
    Func<JsonElement, CancellationToken, Task<object?>> Handler);

public sealed class AgentToolRegistry
{
    private static readonly JsonSerializerOptions ArgumentOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    private readonly ICurrentUserService _currentUser;
    private readonly IReadOnlyDictionary<string, AgentToolDefinition> _tools;

    public AgentToolRegistry(
        ICurrentUserService currentUser,
        IEventService events,
        ITicketService tickets,
        IRegistrationService registrations,
        ICategoryService categories,
        IRoleManagementService roleManagement)
    {
        _currentUser = currentUser;
        _tools = new Dictionary<string, AgentToolDefinition>(StringComparer.Ordinal)
        {
            ["get_roles"] = Definition(
                "get_roles",
                "List application roles and their assigned permissions. Available only to administrators.",
                null,
                """{"name":"get_roles","description":"List application roles and their assigned permissions. Available only to administrators.","parameters":{"type":"OBJECT","properties":{}}}""",
                false,
                (_, cancellationToken) => AsObject(roleManagement.GetRolesAsync(cancellationToken)),
                requiredRole: "Admin"),
            ["get_permissions"] = Definition(
                "get_permissions",
                "List permission names that can be assigned to a role. Available only to administrators.",
                null,
                """{"name":"get_permissions","description":"List permission names that can be assigned to a role. Available only to administrators.","parameters":{"type":"OBJECT","properties":{}}}""",
                false,
                (_, cancellationToken) => AsObject(roleManagement.GetPermissionsAsync(cancellationToken)),
                requiredRole: "Admin"),
            ["create_role"] = Definition(
                "create_role",
                "Create an active custom role with no permissions. Ask for the role name; description is optional. This action requires explicit confirmation. Available only to administrators.",
                null,
                """{"name":"create_role","description":"Create an active custom role with no permissions. Ask for the role name; description is optional. This action requires explicit confirmation. Available only to administrators.","parameters":{"type":"OBJECT","properties":{"name":{"type":"STRING","minLength":1,"maxLength":50,"description":"Name for the custom role."},"description":{"type":"STRING","maxLength":255,"description":"Optional description of the role."}},"required":["name"]}}""",
                true,
                (args, cancellationToken) =>
                    AsObject(roleManagement.CreateRoleAsync(
                        ReadArguments<CreateRoleRequest>(args),
                        cancellationToken)),
                requiredRole: "Admin"),
            ["get_events"] = Definition(
                "get_events",
                "List events managed by the authenticated organizer, or all active events when permitted.",
                Permissions.Events.ViewOwn,
                """{"name":"get_events","description":"List events managed by the authenticated organizer, or all active events when permitted.","parameters":{"type":"OBJECT","properties":{}}}""",
                false,
                (_, cancellationToken) => AsObject(events.GetManagedEventsAsync(cancellationToken))),
            ["get_event"] = Definition(
                "get_event",
                "Get a managed event by its identifier. The application enforces event ownership.",
                Permissions.Events.ViewOwn,
                """{"name":"get_event","description":"Get a managed event by its identifier. The application enforces event ownership.","parameters":{"type":"OBJECT","properties":{"eventId":{"type":"INTEGER","minimum":1,"description":"Positive event identifier."}},"required":["eventId"]}}""",
                false,
                (args, cancellationToken) =>
                {
                    var input = ReadArguments<EventIdArguments>(args);
                    return AsObject(events.GetManagedEventAsync(input.EventId, cancellationToken));
                }),
            ["get_categories"] = Definition(
                "get_categories",
                "List active event categories so the user can choose the category for an event.",
                Permissions.Categories.View,
                """{"name":"get_categories","description":"List active event categories so the user can choose the category for an event.","parameters":{"type":"OBJECT","properties":{}}}""",
                false,
                (_, cancellationToken) => AsObject(categories.GetCategoriesAsync(cancellationToken))),
            ["get_ticket"] = Definition(
                "get_ticket",
                "Get a ticket tier belonging to an event the authenticated user may access.",
                Permissions.Tickets.ViewOwn,
                """{"name":"get_ticket","description":"Get a ticket tier belonging to an event the authenticated user may access.","parameters":{"type":"OBJECT","properties":{"eventId":{"type":"INTEGER","minimum":1,"description":"Positive event identifier."},"ticketId":{"type":"INTEGER","minimum":1,"description":"Positive ticket identifier."}},"required":["eventId","ticketId"]}}""",
                false,
                (args, cancellationToken) =>
                {
                    var input = ReadArguments<TicketIdArguments>(args);
                    return AsObject(tickets.GetManagedTicketAsync(input.EventId, input.TicketId, cancellationToken));
                }),
            ["get_registration"] = Definition(
                "get_registration",
                "Get one registration. The application enforces attendee ownership unless the caller has all-registration access.",
                Permissions.Registrations.ViewOwn,
                """{"name":"get_registration","description":"Get one registration. The application enforces attendee ownership unless the caller has all-registration access.","parameters":{"type":"OBJECT","properties":{"registrationId":{"type":"INTEGER","minimum":1,"description":"Positive registration identifier."}},"required":["registrationId"]}}""",
                false,
                (args, cancellationToken) =>
                {
                    var input = ReadArguments<RegistrationIdArguments>(args);
                    return AsObject(registrations.GetRegistrationAsync(input.RegistrationId, cancellationToken));
                }),
            ["get_my_registrations"] = Definition(
                "get_my_registrations",
                "List registrations belonging to the authenticated user.",
                Permissions.Registrations.ViewOwn,
                """{"name":"get_my_registrations","description":"List registrations belonging to the authenticated user.","parameters":{"type":"OBJECT","properties":{}}}""",
                false,
                (_, cancellationToken) => AsObject(registrations.GetMyRegistrationsAsync(cancellationToken))),
            ["create_event"] = Definition(
                "create_event",
                "Create a draft event for the authenticated organizer. Ask the user for every required detail; never invent category or date information.",
                Permissions.Events.Create,
                """{"name":"create_event","description":"Create a draft event for the authenticated organizer. Ask the user for every required detail; never invent category or date information.","parameters":{"type":"OBJECT","properties":{"title":{"type":"STRING","minLength":1,"maxLength":200,"description":"Event title."},"description":{"type":"STRING","description":"Optional event description."},"location":{"type":"STRING","minLength":1,"maxLength":255,"description":"Venue or location."},"categoryId":{"type":"INTEGER","minimum":1,"description":"An existing active category identifier from get_categories."},"startTime":{"type":"STRING","format":"date-time","description":"Event start date and time with timezone."},"endTime":{"type":"STRING","format":"date-time","description":"Event end date and time with timezone."}},"required":["title","location","categoryId","startTime","endTime"]}}""",
                false,
                (args, cancellationToken) =>
                    AsObject(events.CreateEventAsync(ReadArguments<EventUpsertRequest>(args), cancellationToken))),
            ["update_event"] = Definition(
                "update_event",
                "Replace details of an event the authenticated user may manage. This action requires explicit confirmation before execution.",
                Permissions.Events.UpdateOwn,
                """{"name":"update_event","description":"Replace details of an event the authenticated user may manage. This action requires explicit confirmation before execution.","parameters":{"type":"OBJECT","properties":{"eventId":{"type":"INTEGER","minimum":1,"description":"Positive event identifier."},"title":{"type":"STRING","minLength":1,"maxLength":200,"description":"Event title."},"description":{"type":"STRING","description":"Optional event description."},"location":{"type":"STRING","minLength":1,"maxLength":255,"description":"Venue or location."},"categoryId":{"type":"INTEGER","minimum":1,"description":"An existing active category identifier."},"startTime":{"type":"STRING","format":"date-time","description":"Event start date and time with timezone."},"endTime":{"type":"STRING","format":"date-time","description":"Event end date and time with timezone."}},"required":["eventId","title","location","categoryId","startTime","endTime"]}}""",
                true,
                (args, cancellationToken) =>
                {
                    var input = ReadArguments<UpdateEventArguments>(args);
                    return AsObject(events.UpdateEventAsync(
                        input.EventId,
                        new EventUpsertRequest
                        {
                            Title = input.Title,
                            Description = input.Description,
                            Location = input.Location,
                            CategoryId = input.CategoryId,
                            StartTime = input.StartTime,
                            EndTime = input.EndTime
                        },
                        cancellationToken));
                }),
            ["create_registration"] = Definition(
                "create_registration",
                "Register the authenticated attendee for an available ticket. The application verifies availability, sales window, and duplicate registration.",
                Permissions.Registrations.Create,
                """{"name":"create_registration","description":"Register the authenticated attendee for an available ticket. The application verifies availability, sales window, and duplicate registration. This action requires explicit confirmation before execution.","parameters":{"type":"OBJECT","properties":{"ticketId":{"type":"INTEGER","minimum":1,"description":"Positive ticket tier identifier."},"quantity":{"type":"INTEGER","minimum":1,"maximum":20,"description":"Number of tickets, from 1 to 20."}},"required":["ticketId","quantity"]}}""",
                true,
                (args, cancellationToken) =>
                    AsObject(registrations.CreateRegistrationAsync(
                        ReadArguments<CreateRegistrationRequest>(args),
                        cancellationToken)))
        };
    }

    internal IReadOnlyList<AgentToolDefinition> GetAvailableTools() =>
        _tools.Values.Where(IsAuthorized).ToArray();

    internal IReadOnlyList<Tool> GetModelTools(IReadOnlyList<AgentToolDefinition> availableTools) =>
        availableTools.Count == 0
            ? []
            : [new Tool
            {
                FunctionDeclarations = availableTools
                    .Select(tool => FunctionDeclaration.FromJson(tool.DeclarationJson)
                        ?? throw new InvalidOperationException($"Invalid schema for {tool.Name}."))
                    .ToList()
            }];

    internal AgentToolDefinition? Find(string? name) =>
        name is not null && _tools.TryGetValue(name, out var tool) ? tool : null;

    internal void EnsureAuthorized(AgentToolDefinition tool)
    {
        if (!IsAuthorized(tool))
            throw new ForbiddenException("You do not have permission to perform this operation.");
    }

    internal Task<object?> ExecuteAsync(
        AgentToolDefinition tool,
        JsonElement arguments,
        CancellationToken cancellationToken)
    {
        EnsureAuthorized(tool);
        ValidateArguments(tool, arguments);
        return tool.Handler(arguments, cancellationToken);
    }

    internal void ValidateArguments(AgentToolDefinition tool, JsonElement arguments)
    {
        switch (tool.Name)
        {
            case "get_events":
            case "get_categories":
            case "get_my_registrations":
            case "get_roles":
            case "get_permissions":
                ValidateEmptyArguments(arguments);
                break;
            case "get_event":
                _ = ReadArguments<EventIdArguments>(arguments);
                break;
            case "get_ticket":
                _ = ReadArguments<TicketIdArguments>(arguments);
                break;
            case "get_registration":
                _ = ReadArguments<RegistrationIdArguments>(arguments);
                break;
            case "create_event":
                _ = ReadArguments<EventUpsertRequest>(arguments);
                break;
            case "update_event":
                _ = ReadArguments<UpdateEventArguments>(arguments);
                break;
            case "create_registration":
                _ = ReadArguments<CreateRegistrationRequest>(arguments);
                break;
            case "create_role":
                _ = ReadArguments<CreateRoleRequest>(arguments);
                break;
            default:
                throw new BadRequestException("The requested operation is not available.");
        }
    }

    private static void ValidateEmptyArguments(JsonElement arguments)
    {
        if (arguments.ValueKind != JsonValueKind.Object || arguments.EnumerateObject().Any())
            throw new BadRequestException("This operation does not accept arguments.");
    }

    private bool IsAuthorized(AgentToolDefinition tool)
    {
        if (tool.RequiredRole is not null)
            return _currentUser.DoesUserHasRole(tool.RequiredRole);
        return tool.Permission is not null && HasPermission(tool.Permission);
    }

    private bool HasPermission(string permission)
    {
        if (_currentUser.DoesUserHasPermission(permission))
            return true;

        var broadPermission = Permissions.GetAllScopePermissionFor(permission);
        return broadPermission is not null && _currentUser.DoesUserHasPermission(broadPermission);
    }

    private static AgentToolDefinition Definition(
        string name,
        string description,
        string? permission,
        string declarationJson,
        bool requiresConfirmation,
        Func<JsonElement, CancellationToken, Task<object?>> handler,
        string? requiredRole = null) =>
        new(name, description, permission, requiredRole, requiresConfirmation, declarationJson, handler);

    private static async Task<object?> AsObject<T>(Task<T> task) => await task;

    private static T ReadArguments<T>(JsonElement arguments)
    {
        if (arguments.ValueKind != JsonValueKind.Object)
            throw new BadRequestException("Tool arguments must be a JSON object.");

        T? value;
        try
        {
            value = JsonSerializer.Deserialize<T>(arguments, ArgumentOptions);
        }
        catch (JsonException)
        {
            throw new BadRequestException("Tool arguments are invalid or incomplete.");
        }

        if (value is null)
            throw new BadRequestException("Tool arguments are invalid.");

        var validationResults = new List<ValidationResult>();
        if (!Validator.TryValidateObject(value, new ValidationContext(value), validationResults, validateAllProperties: true))
            throw new BadRequestException(string.Join(" ", validationResults.Select(result => result.ErrorMessage)));

        return value;
    }

    private sealed record EventIdArguments
    {
        [Range(1, int.MaxValue)]
        public required int EventId { get; init; }
    }

    private sealed record TicketIdArguments
    {
        [Range(1, int.MaxValue)]
        public required int EventId { get; init; }

        [Range(1, int.MaxValue)]
        public required int TicketId { get; init; }
    }

    private sealed record RegistrationIdArguments
    {
        [Range(1, int.MaxValue)]
        public required int RegistrationId { get; init; }
    }

    private sealed record UpdateEventArguments
    {
        [Range(1, int.MaxValue)]
        public required int EventId { get; init; }

        [Required, StringLength(200, MinimumLength = 1)]
        public required string Title { get; init; }

        public string? Description { get; init; }

        [Required, StringLength(255, MinimumLength = 1)]
        public required string Location { get; init; }

        [Range(1, int.MaxValue)]
        public required int CategoryId { get; init; }

        public required DateTimeOffset StartTime { get; init; }
        public required DateTimeOffset EndTime { get; init; }
    }
}
