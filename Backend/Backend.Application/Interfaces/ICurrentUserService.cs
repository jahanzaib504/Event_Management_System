using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Backend.Application.Interfaces;

public interface ICurrentUserService
{
    int? GetCurrentUserId();
    string? GetCurrentUserEmail();
    string? GetCurrentUserRole();
    string? GetCurrentUserName();
    int? GetCurrentUserRoleId();
    bool DoesUserHasPermission(string permission);
    bool DoesUserHasRole(string role);
}
