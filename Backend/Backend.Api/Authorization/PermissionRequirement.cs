

using Backend.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;

namespace Backend.Api.Authorization;

public class PermissionRequirement(string permission): IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}


