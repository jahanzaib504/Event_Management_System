using Backend.Application.Dtos.User;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces;
using Backend.Infrastructure.Interfaces;

namespace Backend.Application.Services;

public sealed class UserService(IUserRepository repository) : IUserService
{
    public async Task<UserResponseDto> GetByIdAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await repository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User was not found.");
        if (user.IsDeleted || !user.IsActive) throw new NotFoundException("User was not found.");
        return ToResponse(user);
    }

    public async Task<IReadOnlyList<UserResponseDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var users = (await repository.GetAllAsync(cancellationToken)).OrderBy(item => item.Id).ToList();
        return users.Select(ToResponse).ToArray();
    }

    public async Task<UserResponseDto> UpdateProfileAsync(
        int userId,
        UpdateUserProfileRequest request,
        CancellationToken cancellationToken)
    {
        var user = await repository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User was not found.");
        if (user.IsDeleted || !user.IsActive) throw new NotFoundException("User was not found.");
        user.FullName = request.FullName.Trim();
        user.Phone = request.Phone?.Trim();
        user.UpdatedAt = DateTime.UtcNow;
        user.UpdatedBy = userId;
        user = await repository.UpdateAsync(user, cancellationToken);
        return ToResponse(user);
    }



    private static UserResponseDto ToResponse(Backend.Domain.Models.User user) =>
        new(user.Id, user.FullName, user.Email, user.Phone,
            new DateTimeOffset(DateTime.SpecifyKind(user.CreatedAt, DateTimeKind.Utc)));
}
