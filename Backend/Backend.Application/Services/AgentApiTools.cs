using System.ComponentModel;
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Application.Dtos.Api;
using Backend.Application.Dtos.Events;
using Backend.Application.Dtos.Role;
using Backend.Application.Dtos.User;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Services;

public sealed class AgentApiTools(
    HttpClient httpClient,
    IHttpContextAccessor httpContextAccessor,
    ILogger<AgentApiTools> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Description("Retrieves the signed-in user's profile.")]
    public Task<AgentToolResult<UserResponseDto>> GetMyProfileAsync(CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => GetDataAsync<UserResponseDto>(HttpMethod.Get, "api/users/me", cancellationToken),
            cancellationToken);

    [Description("Retrieves all users in the system.")]
    public Task<AgentToolResult<IReadOnlyList<UserResponseDto>>> GetAllUsersAsync(CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => GetDataAsync<IReadOnlyList<UserResponseDto>>(HttpMethod.Get, "api/users", cancellationToken),
            cancellationToken);

    [Description("Updates the signed-in user's profile information.")]
    public Task<AgentToolResult<UserResponseDto>> UpdateMyProfileAsync(
        [Description("The updated profile name and phone number.")] UpdateUserProfileRequest request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => SendForDataAsync<UserResponseDto>(HttpMethod.Put, "api/users/me", request, cancellationToken),
            cancellationToken);

    [Description("Assigns a list of roles to a user.")]
    public Task<AgentToolResult<UserResponseDto>> SetUserRolesAsync(
        [Description("The identifier of the user whose roles should be replaced.")] int userId,
        [Description("The role names to assign to the user.")] SetRoleRequestDto request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => SendForDataAsync<UserResponseDto>(
                HttpMethod.Patch, $"api/users/{userId}/role", request, cancellationToken),
            cancellationToken);

    [Description("Lists all active event categories.")]
    public Task<AgentToolResult<IReadOnlyList<CategoryResponse>>> GetCategoriesAsync(CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => GetDataAsync<IReadOnlyList<CategoryResponse>>(HttpMethod.Get, "api/categories", cancellationToken),
            cancellationToken);

    [Description("Gets an active event category by its identifier.")]
    public Task<AgentToolResult<CategoryResponse>> GetCategoryAsync(
        [Description("The category identifier.")] int id,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => GetDataAsync<CategoryResponse>(HttpMethod.Get, $"api/categories/{id}", cancellationToken),
            cancellationToken);

    [Description("Creates an event category.")]
    public Task<AgentToolResult<CategoryResponse>> CreateCategoryAsync(
        [Description("The category name and optional description.")] CategoryUpsertRequest request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => SendForDataAsync<CategoryResponse>(HttpMethod.Post, "api/categories", request, cancellationToken),
            cancellationToken);

    [Description("Updates an existing event category.")]
    public Task<AgentToolResult<CategoryResponse>> UpdateCategoryAsync(
        [Description("The category identifier.")] int id,
        [Description("The updated category name and optional description.")] CategoryUpsertRequest request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => SendForDataAsync<CategoryResponse>(HttpMethod.Put, $"api/categories/{id}", request, cancellationToken),
            cancellationToken);

    [Description("Deletes an event category that is not used by any events.")]
    public Task<AgentToolResult<bool>> DeleteCategoryAsync(
        [Description("The category identifier.")] int id,
        CancellationToken cancellationToken) =>
        ExecuteWithoutDataAsync(HttpMethod.Delete, $"api/categories/{id}", cancellationToken);

    [Description("Lists published events with optional search, category, date-range, and pagination filters.")]
    public Task<AgentToolResult<IReadOnlyList<EventResponse>>> GetPublishedEventsAsync(
        [Description("Optional text to search in event details.")] string? search,
        [Description("Optional category identifier to filter by.")] int? categoryId,
        [Description("Optional inclusive start of the event date range.")] DateTimeOffset? from,
        [Description("Optional inclusive end of the event date range.")] DateTimeOffset? to,
        [Description("The page number, starting at 1.")] int page = 1,
        [Description("The number of events per page, up to 100.")] int pageSize = 12,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>();
        if (search is not null)
            query.Add($"search={Uri.EscapeDataString(search)}");
        if (categoryId.HasValue)
            query.Add($"categoryId={categoryId.Value.ToString(CultureInfo.InvariantCulture)}");
        if (from.HasValue)
            query.Add($"from={Uri.EscapeDataString(from.Value.ToString("O", CultureInfo.InvariantCulture))}");
        if (to.HasValue)
            query.Add($"to={Uri.EscapeDataString(to.Value.ToString("O", CultureInfo.InvariantCulture))}");
        query.Add($"page={page.ToString(CultureInfo.InvariantCulture)}");
        query.Add($"pageSize={pageSize.ToString(CultureInfo.InvariantCulture)}");

        return ExecuteAsync(
            () => GetDataAsync<IReadOnlyList<EventResponse>>(
                HttpMethod.Get, $"api/events?{string.Join("&", query)}", cancellationToken),
            cancellationToken);
    }

    [Description("Gets a published event and its ticket details by identifier.")]
    public Task<AgentToolResult<EventResponse>> GetPublishedEventAsync(
        [Description("The event identifier.")] int id,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => GetDataAsync<EventResponse>(HttpMethod.Get, $"api/events/{id}", cancellationToken),
            cancellationToken);

    [Description("Lists events the current user is allowed to manage.")]
    public Task<AgentToolResult<IReadOnlyList<EventResponse>>> GetManagedEventsAsync(CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => GetDataAsync<IReadOnlyList<EventResponse>>(HttpMethod.Get, "api/events/managed", cancellationToken),
            cancellationToken);

    [Description("Gets an event the current user is allowed to manage.")]
    public Task<AgentToolResult<EventResponse>> GetManagedEventAsync(
        [Description("The event identifier.")] int id,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => GetDataAsync<EventResponse>(HttpMethod.Get, $"api/events/{id}/managed", cancellationToken),
            cancellationToken);

    [Description("Creates a draft event for the current organizer.")]
    public Task<AgentToolResult<EventResponse>> CreateEventAsync(
        [Description("The event title, description, location, category, and schedule.")] EventUpsertRequest request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => SendForDataAsync<EventResponse>(HttpMethod.Post, "api/events", request, cancellationToken),
            cancellationToken);

    [Description("Updates an event the current user is allowed to manage.")]
    public Task<AgentToolResult<EventResponse>> UpdateEventAsync(
        [Description("The event identifier.")] int id,
        [Description("The updated event details and schedule.")] EventUpsertRequest request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => SendForDataAsync<EventResponse>(HttpMethod.Put, $"api/events/{id}", request, cancellationToken),
            cancellationToken);

    [Description("Changes a managed event's status to Draft, Published, Cancelled, or Completed.")]
    public Task<AgentToolResult<EventResponse>> UpdateEventStatusAsync(
        [Description("The event identifier.")] int id,
        [Description("The new event status.")] string status,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => SendForDataAsync<EventResponse>(
                HttpMethod.Patch,
                $"api/events/{id}/status",
                new UpdateEventStatusRequest { Status = status },
                cancellationToken),
            cancellationToken);

    [Description("Soft-deletes an event the current user is allowed to manage.")]
    public Task<AgentToolResult<bool>> DeleteEventAsync(
        [Description("The event identifier.")] int id,
        CancellationToken cancellationToken) =>
        ExecuteWithoutDataAsync(HttpMethod.Delete, $"api/events/{id}", cancellationToken);

    [Description("Lists all roles.")]
    public Task<AgentToolResult<IReadOnlyList<RoleResponse>>> GetRolesAsync(CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => GetDataAsync<IReadOnlyList<RoleResponse>>(HttpMethod.Get, "api/roles", cancellationToken),
            cancellationToken);

    [Description("Gets a role and its permissions by identifier.")]
    public Task<AgentToolResult<RoleResponse>> GetRoleAsync(
        [Description("The role identifier.")] int id,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => GetDataAsync<RoleResponse>(HttpMethod.Get, $"api/roles/{id}", cancellationToken),
            cancellationToken);

    [Description("Lists all permissions available for roles.")]
    public Task<AgentToolResult<IReadOnlyList<PermissionResponse>>> GetPermissionsAsync(CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => GetDataAsync<IReadOnlyList<PermissionResponse>>(HttpMethod.Get, "api/roles/permissions", cancellationToken),
            cancellationToken);

    [Description("Creates a role with the supplied name and optional description.")]
    public Task<AgentToolResult<RoleResponse>> CreateRoleAsync(
        [Description("The role name and optional description.")] CreateRoleRequest request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => SendForDataAsync<RoleResponse>(HttpMethod.Post, "api/roles", request, cancellationToken),
            cancellationToken);

    [Description("Replaces the permissions assigned to a role.")]
    public Task<AgentToolResult<RoleResponse>> SetRolePermissionsAsync(
        [Description("The role identifier.")] int roleId,
        [Description("The permission names to assign to the role.")] SetRolePermissionsRequest request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => SendForDataAsync<RoleResponse>(
                HttpMethod.Put, $"api/roles/{roleId}/permissions", request, cancellationToken),
            cancellationToken);

    [Description("Deletes a role that is not a default role or assigned to the current user.")]
    public Task<AgentToolResult<bool>> DeleteRoleAsync(
        [Description("The role identifier.")] int roleId,
        CancellationToken cancellationToken) =>
        ExecuteWithoutDataAsync(HttpMethod.Delete, $"api/roles/{roleId}", cancellationToken);

    [Description("Registers the current user for an available ticket.")]
    public Task<AgentToolResult<RegistrationResponse>> CreateRegistrationAsync(
        [Description("The ticket identifier and number of tickets to register.")] CreateRegistrationRequest request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => SendForDataAsync<RegistrationResponse>(
                HttpMethod.Post, "api/registrations", request, cancellationToken),
            cancellationToken);

    [Description("Lists registrations belonging to the current user.")]
    public Task<AgentToolResult<IReadOnlyList<RegistrationResponse>>> GetMyRegistrationsAsync(CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => GetDataAsync<IReadOnlyList<RegistrationResponse>>(
                HttpMethod.Get, "api/registrations/mine", cancellationToken),
            cancellationToken);

    [Description("Lists all registrations. Requires permission to view registrations.")]
    public Task<AgentToolResult<IReadOnlyList<RegistrationResponse>>> GetAllRegistrationsAsync(CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => GetDataAsync<IReadOnlyList<RegistrationResponse>>(
                HttpMethod.Get, "api/registrations", cancellationToken),
            cancellationToken);

    [Description("Gets a registration the current user is allowed to access.")]
    public Task<AgentToolResult<RegistrationResponse>> GetRegistrationAsync(
        [Description("The registration identifier.")] int id,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            () => GetDataAsync<RegistrationResponse>(HttpMethod.Get, $"api/registrations/{id}", cancellationToken),
            cancellationToken);

    [Description("Cancels a registration the current user is allowed to access.")]
    public Task<AgentToolResult<RegistrationResponse>> CancelRegistrationAsync(
        [Description("The registration identifier.")] int id,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            await SendWithoutDataAsync(HttpMethod.Delete, $"api/registrations/{id}", null, cancellationToken);
            return await GetDataAsync<RegistrationResponse>(
                HttpMethod.Get, $"api/registrations/{id}", cancellationToken);
        }, cancellationToken);

    private Task<T> GetDataAsync<T>(HttpMethod method, string uri, CancellationToken cancellationToken) =>
        SendForDataAsync<T>(method, uri, null, cancellationToken);

    private async Task<T> SendForDataAsync<T>(
        HttpMethod method,
        string uri,
        object? body,
        CancellationToken cancellationToken)
    {
        using var response = await SendAsync(method, uri, body, cancellationToken);
        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<T>>(JsonOptions, cancellationToken);
        if (apiResponse is null || apiResponse.Data is null)
            throw new HttpRequestException($"The API returned no data for {method} {uri}.");

        return apiResponse.Data!;
    }

    private async Task SendWithoutDataAsync(
        HttpMethod method,
        string uri,
        object? body,
        CancellationToken cancellationToken)
    {
        using var response = await SendAsync(method, uri, body, cancellationToken);
    }

    private async Task<AgentToolResult<T>> ExecuteAsync<T>(
        Func<Task<T>> apiCall,
        CancellationToken cancellationToken)
    {
        try
        {
            return AgentToolResult<T>.Succeeded(await apiCall());
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Agent tool API request failed.");
            return AgentToolResult<T>.Failed(exception.Message);
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "Agent tool API returned invalid JSON.");
            return AgentToolResult<T>.Failed("The API returned an unreadable response.");
        }
        catch (UnauthorizedAccessException exception)
        {
            logger.LogWarning(exception, "Agent tool request has no caller authorization.");
            return AgentToolResult<T>.Failed(exception.Message);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return AgentToolResult<T>.Failed("The API request timed out.");
        }
    }

    private Task<AgentToolResult<bool>> ExecuteWithoutDataAsync(
        HttpMethod method,
        string uri,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            await SendWithoutDataAsync(method, uri, null, cancellationToken);
            return true;
        }, cancellationToken);

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string uri,
        object? body,
        CancellationToken cancellationToken)
    {
        var context = httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException("Agent API tools require an active HTTP request.");
        var authorization = context.Request.Headers["Authorization"].ToString();
        if (string.IsNullOrWhiteSpace(authorization))
            throw new UnauthorizedAccessException("The authenticated caller's authorization header is missing.");

        using var request = new HttpRequestMessage(method, uri);
        request.Headers.TryAddWithoutValidation("Authorization", authorization);
        if (body is not null)
            request.Content = JsonContent.Create(body);

        var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var statusCode = response.StatusCode;
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            response.Dispose();
            throw new HttpRequestException(
                $"Agent API request {method} {uri} failed with HTTP {(int)statusCode}: {errorBody}",
                null,
                statusCode);
        }

        return response;
    }
}
