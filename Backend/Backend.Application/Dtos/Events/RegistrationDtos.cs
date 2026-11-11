using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Dtos.Events;

/// <summary>Request to reserve a quantity of tickets for the signed-in attendee.</summary>
public sealed record CreateRegistrationRequest
{
    /// <summary>Ticket tier to reserve.</summary>
    [Range(1, int.MaxValue)]
    public required int TicketId { get; init; }

    /// <summary>Number of tickets to reserve.</summary>
    [Range(1, 20)]
    public required int Quantity { get; init; }
}

/// <summary>Ticket registration details returned to the attendee or administrator.</summary>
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
