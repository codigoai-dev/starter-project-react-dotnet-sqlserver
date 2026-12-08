using System.Text.Json;
using System.Text.RegularExpressions;

namespace App.Backend;

/// <summary>Reads core/manifest.json and features/*/manifest.json.</summary>
static class Manifests
{
    public record Module(string Id, JsonElement Manifest)
    {
        /// <summary>features/pay_card is the namespace Features.PayCard.</summary>
        public string Namespace => Id == "core" ? "Core" : "Features." + string.Concat(
            Id.Split('_').Select(word => char.ToUpperInvariant(word[0]) + word[1..]));

        public IEnumerable<JsonElement> List(string name) =>
            Manifest.TryGetProperty(name, out var list) ? list.EnumerateArray() : [];

        public IEnumerable<string> Requires => List("requires").Select(need => need.GetString()!);

        public string? Text(string name) =>
            Manifest.TryGetProperty(name, out var value) ? value.GetString() : null;

        public IEnumerable<Type> Types<T>() => typeof(Manifests).Assembly.GetTypes().Where(type =>
            type.Namespace == Namespace + ".Backend" && type is { IsClass: true, IsAbstract: false }
            && typeof(T).IsAssignableFrom(type));

        public Type Type(string folder, string name) =>
            typeof(Manifests).Assembly.GetType($"{Namespace}.Backend.{folder}.{name}")
            ?? throw new InvalidOperationException($"Missing class {Namespace}.Backend.{folder}.{name}");
    }

    public static JsonElement Json(string file) => JsonDocument.Parse(File.ReadAllText(file)).RootElement;

    /// <summary>/docs/[slug] in a manifest is /docs/{slug} to ASP.NET.</summary>
    public static string Route(string path) => Regex.Replace(path, @"\[(\w+)\]", "{$1}");

    public static Dictionary<string, Module> Features() => Directory.GetDirectories("features")
        .Where(folder => File.Exists(Path.Combine(folder, "manifest.json")))
        .Order(StringComparer.Ordinal)
        .Select(folder => new Module(Path.GetFileName(folder), Json(Path.Combine(folder, "manifest.json"))))
        .ToDictionary(module => module.Id);

    /// <summary>Core and every feature that is on and has everything it requires.</summary>
    public static List<Module> Active()
    {
        var pending = Features().Values.Prepend(new Module("core", Json("core/manifest.json")))
            .Where(module => !module.Manifest.TryGetProperty("enabled", out var on) || on.GetBoolean())
            .ToList();
        var active = new List<Module>();
        var grew = true;
        while (grew)
        {
            grew = false;
            foreach (var module in pending.ToList())
            {
                if (!module.Requires.All(need => active.Any(other => other.Id == need))) continue;
                active.Add(module);
                pending.Remove(module);
                grew = true;
            }
        }
        foreach (var module in pending)
            Console.Error.WriteLine($"\"{module.Id}\" is off: something it requires is off.");
        return active;
    }
}
