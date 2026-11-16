using Backend.Application.Dtos.Role;
using Backend.Application.Dtos.User;

namespace Backend.Application.Interfaces;

public interface IUserService
{
    Task<UserResponseDto> GetByIdAsync(int userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<UserResponseDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<UserResponseDto> UpdateProfileAsync(int userId, UpdateUserProfileRequest request, CancellationToken cancellationToken);
    Task<UserResponseDto> SetRolesAsync(int userId, int assignedBy, SetRoleRequestDto dto,  CancellationToken cancellationToken);
    
}
