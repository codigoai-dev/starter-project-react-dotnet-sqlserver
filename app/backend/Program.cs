using App.Backend;
using Core.Backend;
using Microsoft.Extensions.FileProviders;

Env.Load(".env");
if (args.Contains("--migrate"))
{
    await Migrate.Run();
    return;
}

var builder = WebApplication.CreateBuilder(args);
if (Environment.GetEnvironmentVariable("ASPNETCORE_URLS") is null)
    builder.WebHost.UseUrls($"http://*:{Environment.GetEnvironmentVariable("PORT") ?? "3000"}");

var modules = Manifests.Active();
builder.Services.AddSingleton<Database>();
// Features are not listed here: only the ones that are on get to register services and routes.
foreach (var module in modules)
    foreach (var type in module.Types<IServices>())
        ((IServices)Activator.CreateInstance(type)!).Add(builder.Services);

var app = builder.Build();
var site = new Site();
var pages = new Pages(site, modules);

app.UseErrorPages(pages);
app.UseSameOrigin(site);
var files = Path.GetFullPath(Environment.GetEnvironmentVariable("STATIC_DIR") ?? "dist/client");
if (Directory.Exists(files))
{
    // index.html is only the template for pages.
    app.UseWhen(context => context.Request.Path != "/index.html",
        branch => branch.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(files) }));
}
app.UseRouting();

foreach (var module in modules)
{
    foreach (var api in module.List("api"))
    {
        var type = module.Type("Api", api.GetProperty("handler").GetString()!);
        var group = app.MapGroup(Manifests.Route(api.GetProperty("path").GetString()!));
        // Cross-site posts are already refused by UseSameOrigin.
        group.DisableAntiforgery();
        ((IApi)ActivatorUtilities.CreateInstance(app.Services, type)).Map(group);
    }
}
pages.Map(app);

app.Run();
