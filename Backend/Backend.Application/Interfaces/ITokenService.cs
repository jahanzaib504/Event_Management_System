using Backend.Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Backend.Application.Interfaces;

public interface ITokenService
{
    Task<(string Token, DateTime ExpiresAt, string RefreshToken, List<string> permissions)> CreateToken(
        User user,
        CancellationToken cancellationToken);
}
