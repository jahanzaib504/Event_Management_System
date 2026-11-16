using Backend.Application.Interfaces;
using Backend.Domain.Models;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Backend.Application.Services;

public class TokenService(AppDbContext db, IConfiguration config) : ITokenService
{
    
    public async Task<(string, DateTime, string, List<string>)> CreateToken(
        User user,
        CancellationToken cancellationToken)
    {
        var jwtSettings = config.GetSection("JwtSettings");
        var secretKey = Encoding.UTF8.GetBytes(jwtSettings["Secret"]!);



        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        // Fetch the permissions user has
        var permissions = await db.UserRoles
            .AsNoTracking()
            .Where(ur => ur.UserId == user.Id &&
                         ur.Role.IsActive &&
                         !ur.Role.IsDeleted)
            .SelectMany(ur => ur.Role.RolePermissions)
            .Select(rp => rp.Permission.Name)
            .Distinct()
            .ToListAsync(cancellationToken);

        foreach (var p in permissions)
        {
            claims.Add(new Claim("permission", p));
        }

        var roles = await db.UserRoles
            .AsNoTracking()
            .Where(userRole => userRole.UserId == user.Id &&
                               userRole.Role.IsActive &&
                               !userRole.Role.IsDeleted)
            .Select(userRole => userRole.Role.Name)
            .Distinct()
            .ToListAsync(cancellationToken);
        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var key = new SymmetricSecurityKey(secretKey);
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiresAt = DateTime.UtcNow.AddMinutes(double.Parse(jwtSettings["ExpirationInMinutes"]!));
        var token = new JwtSecurityToken(
            issuer: jwtSettings["Issuer"],
            audience: jwtSettings["Audience"],
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds
        );
        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt, "", permissions);

    }
}
