
using System.Reflection;

namespace Backend.Application.Authorization;

public static class Permissions
{
    public const string ClaimType = "permission";

    public static class Users
    {
        public const string View = "users:view";
        public const string ViewOwn = "users:view:own";
        public const string Create = "users:create";
        public const string Update = "users:update";
        public const string UpdateOwn = "users:update:own";
        public const string Delete = "users:delete";
        public const string DeleteOwn = "users:delete:own";
    }

    public static class Tickets
    {
        public const string View = "tickets:view";
        public const string ViewOwn = "tickets:view:own";
        public const string Create = "tickets:create";
        public const string Update = "tickets:update";
        public const string UpdateOwn = "tickets:update:own";
        public const string Delete = "tickets:delete";
        public const string DeleteOwn = "tickets:delete:own";
    }

    public static class Events
    {
        public const string View = "events:view";
        public const string ViewOwn = "events:view:own";
        public const string Create = "events:create";
        public const string Update = "events:update";
        public const string UpdateOwn = "events:update:own";
        public const string Delete = "events:delete";
        public const string DeleteOwn = "events:delete:own";
    }

    public static class Registrations
    {
        public const string View = "registrations:view";
        public const string ViewOwn = "registrations:view:own";
        public const string Create = "registrations:create";
        public const string Update = "registrations:update";
        public const string UpdateOwn = "registrations:update:own";
        public const string Delete = "registrations:delete";
        public const string DeleteOwn = "registrations:delete:own";
    }

    public static class Categories
    {
        public const string View = "categories:view";
        public const string Create = "categories:create";
        public const string Update = "categories:update";
        public const string Delete = "categories:delete";
    }

    public static class UserRoles
    {
        public const string View = "user-roles:view";
        public const string Create = "user-roles:create";
        public const string Update = "user-roles:update";
        public const string Delete = "user-roles:delete";
    }

    public static class Roles
    {
        public const string View = "roles:view";
        public const string Create = "roles:create";
        public const string AssignPermissions = "roles:assign-permissions";
    }

    public static string? GetAllScopePermissionFor(string ownPermission) =>
        ownPermission switch
        {
            Users.ViewOwn => Users.View,
            Users.UpdateOwn => Users.Update,
            Users.DeleteOwn => Users.Delete,
            Tickets.ViewOwn => Tickets.View,
            Tickets.UpdateOwn => Tickets.Update,
            Tickets.DeleteOwn => Tickets.Delete,
            Events.ViewOwn => Events.View,
            Events.UpdateOwn => Events.Update,
            Events.DeleteOwn => Events.Delete,
            Registrations.ViewOwn => Registrations.View,
            Registrations.UpdateOwn => Registrations.Update,
            Registrations.DeleteOwn => Registrations.Delete,
            _ => null
        };

    public static IReadOnlyList<string> GetAll()
    {
        return typeof(Permissions)
            .GetNestedTypes(BindingFlags.Public | BindingFlags.Static)
            .SelectMany(t => t.GetFields(
                BindingFlags.Public |
                BindingFlags.Static |
                BindingFlags.FlattenHierarchy))
            .Where(f =>
                f.IsLiteral &&
                !f.IsInitOnly &&
                f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!)
            .Distinct()
            .ToList();
    }
}
