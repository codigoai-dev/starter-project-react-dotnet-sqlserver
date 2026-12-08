namespace Core.Backend;

/// <summary>API routes, served under the path the manifest gives them.</summary>
public interface IApi
{
    void Map(IEndpointRouteBuilder api);
}

/// <summary>
/// Registers a module's services. Optional: put the class directly in the module's Backend namespace.
/// Only modules that are on are asked.
/// </summary>
public interface IServices
{
    void Add(IServiceCollection services);
}
