using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Dtos.Events;

/// <summary>Event details returned to clients.</summary>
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

/// <summary>Fields used to create or update an event.</summary>
public sealed record EventUpsertRequest
{
    /// <summary>Event title.</summary>
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Title { get; init; }

    /// <summary>Optional event description.</summary>
    public string? Description { get; init; }

    /// <summary>Physical address or virtual event location.</summary>
    [Required, StringLength(255, MinimumLength = 1)]
    public required string Location { get; init; }

    /// <summary>Existing category ID.</summary>
    [Range(1, int.MaxValue)]
    public required int CategoryId { get; init; }

    /// <summary>Event start including its UTC offset.</summary>
    public required DateTimeOffset StartTime { get; init; }

    /// <summary>Event end including its UTC offset.</summary>
    public required DateTimeOffset EndTime { get; init; }
}

/// <summary>Requested event lifecycle status.</summary>
public sealed record UpdateEventStatusRequest
{
    /// <summary>Draft, Published, Cancelled, or Completed.</summary>
    [Required]
    public required string Status { get; init; }
}
