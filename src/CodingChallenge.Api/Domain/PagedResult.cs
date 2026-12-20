namespace CodingChallenge.Api.Domain;

/// <summary>One page of a larger result. <c>TotalCount</c> is the number of items on all pages.</summary>
public record PagedResult<T>(List<T> Items, int Page, int PageSize, int TotalCount);
