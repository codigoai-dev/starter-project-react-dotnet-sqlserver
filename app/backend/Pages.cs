using System.Net;
using System.Text.Json;
using Core.Backend;

namespace App.Backend;

/// <summary>Wiring for pages: one route per manifest page, plus robots, sitemap and the welcome page.</summary>
class Pages(Site site, List<Manifests.Module> modules)
{
    private const string Vite = "http://localhost:5173";
    private static readonly string[] Reads = ["GET", "HEAD"];
    private readonly bool dev = Environment.GetEnvironmentVariable("APP_DEV") == "1";

    private record Page(string Path, JsonElement Info, Type? Loader)
    {
        public string? Text(string name) => Info.TryGetProperty(name, out var value) ? value.GetString() : null;
        public bool Indexable => Info.TryGetProperty("indexable", out var set) ? set.GetBoolean() : Text("area") == "public";
    }

    private record State(int Status, string Route, object? Data, IReadOnlyDictionary<string, string> Params, object? User);

    private record Head(string Title, string Description, string? Canonical);

    public void Map(WebApplication app)
    {
        var pages = modules.SelectMany(module => module.List("pages").Select(info => new Page(
            info.GetProperty("path").GetString()!, info,
            info.TryGetProperty("loader", out var loader) ? module.Type("Loaders", loader.GetString()!) : null))).ToList();

        app.MapMethods("/robots.txt", Reads, () => Results.Text(site.IsPrivate
            ? "User-agent: *\nDisallow: /\n"
            : $"User-agent: *\nDisallow: /api/\nSitemap: {site.Url}/sitemap.xml\n"));
        app.MapMethods("/sitemap.xml", Reads, () => Results.Content(SitemapXml(pages), "application/xml; charset=utf-8"));
        // The bare-project manual. Delete welcome.html when you build the home page.
        if (File.Exists("welcome.html"))
            app.MapMethods("/", Reads, () => Results.Content(File.ReadAllText("welcome.html"), "text/html; charset=utf-8"));
        foreach (var page in pages)
            app.MapMethods(Manifests.Route(page.Path), Reads, (RequestDelegate)(context => Show(context, page)));
    }

    private string SitemapXml(List<Page> pages)
    {
        var paths = site.IsPrivate ? [] : pages.Where(page => page.Indexable && !page.Path.Contains('['))
            .Select(page => page.Path).Concat(Sitemap.Extra);
        var urls = string.Concat(paths.Select(path => $"<url><loc>{WebUtility.HtmlEncode(site.Url + path)}</loc></url>"));
        return "<?xml version=\"1.0\" encoding=\"UTF-8\"?><urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">"
            + urls + "</urlset>";
    }

    private async Task Show(HttpContext context, Page page)
    {
        var values = context.Request.RouteValues.ToDictionary(pair => pair.Key, pair => pair.Value?.ToString() ?? "");
        var query = context.Request.Query.ToDictionary(pair => pair.Key, pair => pair.Value.ToString());
        var user = await Session.User(context);
        object? data = null;
        if (page.Loader is not null)
        {
            var loader = (ILoader)ActivatorUtilities.CreateInstance(context.RequestServices, page.Loader);
            data = await loader.Load(new PageRequest(values, query, user, context));
        }
        var result = data as PageResult ?? new PageResult(data);
        await Send(context, new State(200, page.Path, result.Data, values, user), page, result);
    }

    private static State Blank(int status) => new(status, "", null, new Dictionary<string, string>(), null);

    public Task Error(HttpContext context, int status)
    {
        var shown = status is 401 or 403 or 404 ? status : 500;
        return Send(context, Blank(shown), null, null);
    }

    private Head HeadFor(HttpContext context, int status, Page? page, PageResult? result)
    {
        var ok = status == 200;
        var title = !ok ? $"Error {status}" : result?.Title ?? page?.Text("title") ?? page?.Text("label");
        var indexable = result?.Indexable ?? page?.Indexable ?? false;
        return new Head(
            !ok ? title! : title is null ? site.Name : $"{title} · {site.Name}",
            result?.Description ?? page?.Text("description") ?? site.Description,
            ok && indexable && !site.IsPrivate ? site.Url + context.Request.Path.ToUriComponent() : null);
    }

    private async Task Send(HttpContext context, State state, Page? page, PageResult? result)
    {
        var head = HeadFor(context, state.Status, page, result);
        var response = context.Response;
        // An error keeps its own status code, such as 405, while showing one of the error pages.
        if (state.Status == 200 || response.StatusCode < 400) response.StatusCode = state.Status;
        response.Headers.Vary = "x-page";
        // In-place navigation asks for the page's data instead of HTML.
        if (context.Request.Headers.ContainsKey("x-page"))
        {
            response.Headers["x-page"] = "1";
            response.Headers.CacheControl = "no-store";
            await response.WriteAsJsonAsync(new { state, head });
            return;
        }
        var html = Html(state, head);
        response.ContentType = "text/html; charset=utf-8";
        await response.WriteAsync(html);
    }

    private string Html(State state, Head head)
    {
        var tags = $"<title>{WebUtility.HtmlEncode(head.Title)}</title>\n  "
            + $"<meta name=\"description\" content=\"{WebUtility.HtmlEncode(head.Description)}\">\n  "
            + (head.Canonical is null ? "<meta name=\"robots\" content=\"noindex, nofollow\">"
                : $"<link rel=\"canonical\" href=\"{WebUtility.HtmlEncode(head.Canonical)}\">");
        string template;
        var body = "";
        if (dev)
        {
            template = File.ReadAllText("index.html").Replace("src=\"/", $"src=\"{Vite}/")
                .Replace("<!--head-->", $"<!--head-->\n  <script type=\"module\" src=\"{Vite}/@vite/client\"></script>");
        }
        else
        {
            template = File.ReadAllText("dist/client/index.html");
            if (File.Exists("dist/head.html")) tags += File.ReadAllText("dist/head.html");
            var prebuilt = $"dist/pages/{Uri.EscapeDataString(state.Route)}.html";
            if (state is { Status: 200, User: null } && File.Exists(prebuilt)) body = File.ReadAllText(prebuilt);
        }
        // System.Text.Json writes "<" as <, so data can't close the script tag.
        var data = JsonSerializer.Serialize(state, JsonSerializerOptions.Web);
        return template.Replace("<!--head-->", tags).Replace("<!--app-->", body)
            .Replace("<!--state-->", $"<script type=\"application/json\" id=\"state\">{data}</script>");
    }
}
