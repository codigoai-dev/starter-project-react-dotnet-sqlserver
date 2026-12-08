namespace Core.Backend;

/// <summary>
/// Returns a page's data. It is sent to the browser as JSON, so return only what the page may show.
/// Return a PageResult to set the title or description from the data. To show an error page: throw new PageError(404).
/// Constructor parameters are injected, for example Database.
/// </summary>
public interface ILoader
{
    Task<object?> Load(PageRequest page);
}

/// <summary>What a page loader receives.</summary>
public record PageRequest(IReadOnlyDictionary<string, string> Params, IReadOnlyDictionary<string, string> Query,
    object? User, HttpContext Http);

public record PageResult(object? Data, string? Title = null, string? Description = null, bool? Indexable = null);

/// <summary>404, 401 or 403, from a loader or an API route.</summary>
public class PageError(int status) : Exception($"Status {status}")
{
    public int Status { get; } = status;
}
