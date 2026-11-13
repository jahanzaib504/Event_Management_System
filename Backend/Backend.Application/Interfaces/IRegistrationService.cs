using Backend.Application.Dtos.Events;

namespace Backend.Application.Interfaces;

public interface IRegistrationService
{
    Task<RegistrationResponse> CreateRegistrationAsync(CreateRegistrationRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<RegistrationResponse>> GetMyRegistrationsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<RegistrationResponse>> GetAllRegistrationsAsync(CancellationToken cancellationToken);
    Task<RegistrationResponse> GetRegistrationAsync(int id, CancellationToken cancellationToken);
    Task<RegistrationResponse> CancelRegistrationAsync(int id, CancellationToken cancellationToken);
}
