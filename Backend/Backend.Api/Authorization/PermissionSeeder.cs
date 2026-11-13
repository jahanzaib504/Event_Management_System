using Backend.Application.Authorization;
using Backend.Domain.Models;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Backend.Api.Authorization;

public static class PermissionSeeder
{
    // Seed permissions to database if they do not exist
    public static async Task SeedPermissionsAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var definedPermissions = Permissions.GetAll();

        // Fetch existing permission names in a single query
        var existingPermissions = await db.Permissions
            .AsNoTracking()
            .Select(p => p.Name)
            .ToListAsync();

        var missingPermissions = definedPermissions
            .Where(p => !existingPermissions.Contains(p))
            .Select(p => new Permission
            {
                Name = p
                // Add Description or CreatedAt here if your entity requires them
            })
            .ToList();

        if (missingPermissions.Count > 0)
        {
            await db.Permissions.AddRangeAsync(missingPermissions);
            await db.SaveChangesAsync();
        }
    }
}