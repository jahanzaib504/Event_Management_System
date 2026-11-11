using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Dtos.Events;

/// <summary>Ticket price, sales window, and remaining quantity.</summary>
public sealed record TicketResponse(
    int Id,
    int EventId,
    string Name,
    decimal Price,
    int QuantityAvailable,
    DateTimeOffset? SalesStartTime,
    DateTimeOffset? SalesEndTime);

/// <summary>Fields used to create or update a ticket tier.</summary>
public sealed record TicketUpsertRequest
{
    /// <summary>Ticket tier name.</summary>
    [Required, StringLength(100, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>Non-negative ticket price.</summary>
    [Range(typeof(decimal), "0", "4999999.99")]
    public required decimal Price { get; init; }

    /// <summary>Tickets available for sale.</summary>
    [Range(0, int.MaxValue)]
    public required int QuantityAvailable { get; init; }

    /// <summary>Optional start of the sales window.</summary>
    public DateTimeOffset? SalesStartTime { get; init; }

    /// <summary>Optional end of the sales window.</summary>
    public DateTimeOffset? SalesEndTime { get; init; }
}
