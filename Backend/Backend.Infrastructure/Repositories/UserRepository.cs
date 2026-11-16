using Backend.Domain.Models;
using Backend.Infrastructure.Data;
using Backend.Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Backend.Infrastructure.Repositories;

public class UserRepository: IUserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .Include(u => u.UserRoles)
                .ThenInclude(userRole => userRole.Role)
            .SingleOrDefaultAsync(u => u.Id == id && !u.IsDeleted, cancellationToken);
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .Include(u => u.UserRoles)
                .ThenInclude(userRole => userRole.Role)
            .SingleOrDefaultAsync(u => u.Email == email && !u.IsDeleted, cancellationToken);
    }

    public async Task<User> CreateAsync(User user, CancellationToken cancellationToken = default)
    {
        await _context.Users.AddAsync(user, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return await _context.Users
            .Include(u => u.UserRoles)
                .ThenInclude(userRole => userRole.Role)
            .SingleAsync(u => u.Id == user.Id, cancellationToken);
    }

    public async Task<User> UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        var existingUser = await _context.Users
            .Include(u => u.UserRoles)
      
            .SingleOrDefaultAsync(u => u.Id == user.Id, cancellationToken);
        if (existingUser == null)
        {
            throw new KeyNotFoundException($"User with ID {user.Id} was not found.");
        }

        _context.Entry(existingUser).CurrentValues.SetValues(user);
        existingUser.IsDeleted = false;
        await _context.SaveChangesAsync(cancellationToken);

        return await _context.Users
            .Include(u => u.UserRoles)
                .ThenInclude(userRole => userRole.Role)
            .SingleAsync(u => u.Id == user.Id, cancellationToken);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (user == null)
        {
            return false;
        }

        user.IsDeleted = true;
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
    public async Task<IEnumerable<User>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .Include(u => u.UserRoles)
                .ThenInclude(userRole => userRole.Role)
            .Where(u => !u.IsDeleted)
            .ToListAsync(cancellationToken);
    }
    public async Task<bool> Exists(string email, CancellationToken cancellationToken = default)
    {
        return await _context.Users.AnyAsync(u => u.Email == email && !u.IsDeleted, cancellationToken);
    }

    public Task<Role?> GetRoleByNameAsync(string name, CancellationToken cancellationToken = default) =>
        _context.Roles.SingleOrDefaultAsync(role => role.Name == name && role.IsActive && !role.IsDeleted, cancellationToken);

    public async Task<bool> SetRolesAsync(
        int userId,
        int assignedBy,
        IEnumerable<string> roles,
        CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .Include(u => u.UserRoles)
            .SingleOrDefaultAsync(
                u => u.Id == userId && !u.IsDeleted,
                cancellationToken);

        if (user is null)
            return false;

        var roleNames = roles
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var roleIds = await _context.Roles
            .Where(r => r.IsActive && !r.IsDeleted && roleNames.Contains(r.Name))
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);

        // Remove existing roles
        _context.UserRoles.RemoveRange(user.UserRoles);

        // Assign new roles
        var newUserRoles = roleIds.Select(roleId => new UserRole
        {
            UserId = userId,
            RoleId = roleId
        });

        await _context.UserRoles.AddRangeAsync(
            newUserRoles,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
