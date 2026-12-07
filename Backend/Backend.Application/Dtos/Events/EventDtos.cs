using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Dtos.Events;
using System.ComponentModel;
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

    [Description("Optional description of the event.")]
    public string? Description { get; init; }

    [Description("Location of the event.")]
    [Required, StringLength(255, MinimumLength = 1)]
    public required string Location { get; init; }

    [Description("Category ID of the event must be a positive integer.")]
    [Range(1, int.MaxValue)]
    public required int CategoryId { get; init; }

    [Description("Start time of the event in UTC.")]
    public required DateTimeOffset StartTime { get; init; }

    [Description("End time of the event in UTC. Must be after the start time.")]
    public required DateTimeOffset EndTime { get; init; }
}

public sealed record UpdateEventStatusRequest
{
    [Required]
    public required string Status { get; init; }
}
