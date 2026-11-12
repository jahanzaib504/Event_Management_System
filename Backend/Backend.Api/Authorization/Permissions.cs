using System.Reflection;

namespace Backend.Api.Authorization;

public static class Permissions
{
    public const string ClaimType = "permission";

    public static class Users
    {
        public const string View = "users:view";
        public const string Create = "users:create";
        public const string Update = "users:update";
        public const string Delete = "users:delete";
    }

    public static class Tickets
    {
        public const string View = "tickets:view";
        public const string Create = "tickets:create";
        public const string Update = "tickets:update";
        public const string Delete = "tickets:delete";
    }

    public static class Events
    {
        public const string View = "events:view";
        public const string Create = "events:create";
        public const string Update = "events:update";
        public const string Delete = "events:delete";
    }

    public static class Registrations
    {
        public const string View = "registrations:view";
        public const string Create = "registrations:create";
        public const string Update = "registrations:update";
        public const string Delete = "registrations:delete";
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

    public static IReadOnlyList<string> GetAll()
    {
        return typeof(Permissions)
            .GetNestedTypes(BindingFlags.Public | BindingFlags.Static)
            .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy))
            .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!)
            .Distinct()
            .ToList();
    }
}