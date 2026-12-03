using Backend.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Backend.Application.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public int? GetCurrentUserId()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var idClaim = user?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                      ?? user?.FindFirst("sub")?.Value
                      ?? user?.FindFirst("nameid")?.Value;

        if (int.TryParse(idClaim, out int id))
        {
            return id;
        }
        return null;
    }

    public string? GetCurrentUserEmail()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        return user?.FindFirst(ClaimTypes.Email)?.Value
            ?? user?.FindFirst("email")?.Value;
    }

    public string? GetCurrentUserRole()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        return user?.FindFirst(ClaimTypes.Role)?.Value
            ?? user?.FindFirst("role")?.Value;
    }

    public string? GetCurrentUserName()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        return user?.FindFirst(ClaimTypes.Name)?.Value
            ?? user?.FindFirst("name")?.Value
            ?? GetCurrentUserEmail();
    }
    public int? GetCurrentUserRoleId()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var roleIdClaim = user?.FindFirst("role_id")?.Value;

        if (int.TryParse(roleIdClaim, out int roleId))
        {
            return roleId;
        }
        return null;
    }
    public bool DoesUserHasPermission(string permission)
    {
        var permissions = _httpContextAccessor.HttpContext?
            .User.FindAll("permission")
            .Select(c => c.Value);

        return permissions?.Contains(permission, StringComparer.OrdinalIgnoreCase) ?? false;
    }

    public bool DoesUserHasRole(string role) =>
        _httpContextAccessor.HttpContext?.User.IsInRole(role) ?? false;
}
