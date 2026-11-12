using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Dtos.Events;

public sealed record CategoryResponse(
    int Id,
    string Name,
    string? Description);

public sealed record CategoryUpsertRequest
{
    [Required, StringLength(100, MinimumLength = 1)]
    public required string Name { get; init; }

    public string? Description { get; init; }
}
