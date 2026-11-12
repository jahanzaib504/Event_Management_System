using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Dtos.Events;

public sealed record CreateRegistrationRequest
{
    [Range(1, int.MaxValue)]
    public required int TicketId { get; init; }

    [Range(1, 20)]
    public required int Quantity { get; init; }
}

public sealed record RegistrationResponse(
    int Id,
    int UserId,
    int TicketId,
    int EventId,
    string EventTitle,
    string TicketName,
    int Quantity,
    decimal TotalPrice,
    string Status,
    DateTimeOffset RegistrationDate);
