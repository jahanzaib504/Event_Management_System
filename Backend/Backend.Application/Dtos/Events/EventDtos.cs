using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Dtos.Events;

public sealed record EventResponse(
    int Id,
    int OrganizerId,
    string OrganizerName,
    int CategoryId,
    string CategoryName,
    string Title,
    string? Description,
    string Location,
    DateTimeOffset StartTime,
    DateTimeOffset EndTime,
    string Status,
    IReadOnlyList<TicketResponse> Tickets);

public sealed record EventUpsertRequest
{
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Title { get; init; }

    public string? Description { get; init; }

    [Required, StringLength(255, MinimumLength = 1)]
    public required string Location { get; init; }

    [Range(1, int.MaxValue)]
    public required int CategoryId { get; init; }

    public required DateTimeOffset StartTime { get; init; }

    public required DateTimeOffset EndTime { get; init; }
}

public sealed record UpdateEventStatusRequest
{
    [Required]
    public required string Status { get; init; }
}
