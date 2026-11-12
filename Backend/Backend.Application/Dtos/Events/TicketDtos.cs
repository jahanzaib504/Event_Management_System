using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Dtos.Events;

public sealed record TicketResponse(
    int Id,
    int EventId,
    string Name,
    decimal Price,
    int QuantityAvailable,
    DateTimeOffset? SalesStartTime,
    DateTimeOffset? SalesEndTime);

public sealed record TicketUpsertRequest
{
    [Required, StringLength(100, MinimumLength = 1)]
    public required string Name { get; init; }

    [Range(typeof(decimal), "0", "4999999.99")]
    public required decimal Price { get; init; }

    [Range(0, int.MaxValue)]
    public required int QuantityAvailable { get; init; }

    public DateTimeOffset? SalesStartTime { get; init; }

    public DateTimeOffset? SalesEndTime { get; init; }
}
