using Core.Backend;

namespace App.Backend;

static class Web
{
    /// <summary>Every error or unknown URL ends here. Messages are fixed; details stay in the server log.</summary>
    public static void UseErrorPages(this WebApplication app, Pages pages) => app.Use(async (context, next) =>
    {
        try
        {
            await next(context);
        }
        catch (Exception error) when (!context.Response.HasStarted)
        {
            context.Response.Clear();
            context.Response.StatusCode = error switch
            {
                PageError page => page.Status,
                BadHttpRequestException bad => bad.StatusCode,
                _ => 500,
            };
            if (context.Response.StatusCode >= 500)
                app.Logger.LogError(error, "Request failed: {Path}", context.Request.Path);
        }

        var response = context.Response;
        // Leaves alone any error body a route wrote itself.
        if (response.HasStarted || response.StatusCode < 400 || response.ContentType is not null) return;
        if (context.Request.Path.StartsWithSegments("/api"))
            await response.WriteAsJsonAsync(new { error = response.StatusCode == 404 ? "Not found" : "Request failed" });
        else
            await pages.Error(context, response.StatusCode);
    });

    /// <summary>
    /// Refuses changes sent from another website. The sender must match this request's scheme, host and port,
    /// or the site's public address (which covers a proxy that handles HTTPS in front of the app).
    /// </summary>
    public static void UseSameOrigin(this WebApplication app, Site site) => app.Use(async (context, next) =>
    {
        var request = context.Request;
        var origin = request.Headers.Origin.ToString();
        var safe = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method)
            || HttpMethods.IsOptions(request.Method);
        if (!safe && origin != "" && request.Path.StartsWithSegments("/api"))
        {
            var from = OriginOf(origin);
            if (from is null || (from != OriginOf($"{request.Scheme}://{request.Host}") && from != OriginOf(site.Url)))
            {
                context.Response.StatusCode = 403;
                return;
            }
        }
        await next(context);
    });

    private static string? OriginOf(string address) => Uri.TryCreate(address, UriKind.Absolute, out var uri)
        ? uri.GetLeftPart(UriPartial.Authority).ToLowerInvariant() : null;
}
