
namespace Backend.Application.Dtos.Other;
public sealed record PagedResult<T>(IEnumerable<T> Data, int Page, int PageSize, int TotalCount);