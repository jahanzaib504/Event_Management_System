using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Dtos.Events;

/// <summary>Event category shown in discovery and event details.</summary>
public sealed record CategoryResponse(
    int Id,
    string Name,
    string? Description);

/// <summary>Fields used to create or update an event category.</summary>
public sealed record CategoryUpsertRequest
{
    /// <summary>Unique category name.</summary>
    [Required, StringLength(100, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>Optional category description.</summary>
    public string? Description { get; init; }
}
