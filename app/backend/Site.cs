namespace App.Backend;

/// <summary>core/site.json, with SITE_URL overriding the url.</summary>
class Site
{
    public string Name { get; }
    public string Description { get; }
    public string Url { get; }
    public bool IsPrivate { get; }

    public Site()
    {
        var site = Manifests.Json("core/site.json");
        Name = site.GetProperty("name").GetString()!;
        Description = site.GetProperty("description").GetString()!;
        Url = (Environment.GetEnvironmentVariable("SITE_URL") ?? site.GetProperty("url").GetString()!).TrimEnd('/');
        IsPrivate = site.TryGetProperty("mode", out var mode) && mode.GetString() == "private";
    }
}
