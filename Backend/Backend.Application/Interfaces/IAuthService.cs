using Backend.Application.Dtos.Auth;

namespace Backend.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterUserAsync(AuthRegisterRequestDto request, CancellationToken cancellationToken);
    Task<AuthResponseDto> LoginAsync(AuthLoginRequestDto request, CancellationToken cancellationToken);
}
