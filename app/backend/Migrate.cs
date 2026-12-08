using System.Text.RegularExpressions;
using Core.Backend;
using Microsoft.Data.SqlClient;

namespace App.Backend;

/// <summary>
/// npm run migrate. Runs plain SQL once each: core migrations, then every feature's backend/db/migrations/*.sql
/// (required features first), then every backend/db/seed.sql. Applied files are recorded in schema_migrations.
/// </summary>
static class Migrate
{
    private record Script(string Id, string File);

    private static void Visit(string id, Dictionary<string, Manifests.Module> all, List<string> ordered, HashSet<string> seen)
    {
        if (!all.TryGetValue(id, out var module) || !seen.Add(id)) return;
        foreach (var need in module.Requires) Visit(need, all, ordered, seen);
        if (module.Text("replaces") is { } old) Visit(old, all, ordered, seen);
        ordered.Add(id);
    }

    private static List<Script> Scripts()
    {
        var all = Manifests.Features();
        var ordered = new List<string>();
        var seen = new HashSet<string>();
        foreach (var id in all.Keys) Visit(id, all, ordered, seen);

        var list = Migrations("core", "core").ToList();
        Seed("core", "core", list);
        foreach (var id in ordered) list.AddRange(Migrations(id, $"features/{id}"));
        foreach (var id in ordered) Seed(id, $"features/{id}", list);
        return list;
    }

    private static IEnumerable<Script> Migrations(string id, string folder)
    {
        var dir = $"{folder}/backend/db/migrations";
        return !Directory.Exists(dir) ? [] : Directory.GetFiles(dir, "*.sql").Order(StringComparer.Ordinal)
            .Select(file => new Script($"{id}/{Path.GetFileNameWithoutExtension(file)}", file));
    }

    private static void Seed(string id, string folder, List<Script> list)
    {
        var file = $"{folder}/backend/db/seed.sql";
        if (File.Exists(file)) list.Add(new Script($"{id}/seed", file));
    }

    /// <summary>Creates the database named in DATABASE_URL if it is missing.</summary>
    private static async Task CreateDatabase()
    {
        var settings = new SqlConnectionStringBuilder(Database.ConnectionString);
        var name = settings.InitialCatalog;
        if (name == "") return;
        settings.InitialCatalog = "master";
        try
        {
            await using var db = new SqlConnection(settings.ConnectionString);
            await db.OpenAsync();
            await using var create = new SqlCommand(
                "if db_id(@name) is null begin declare @sql nvarchar(300) = N'create database ' + quotename(@name); exec (@sql); end", db);
            create.Parameters.AddWithValue("@name", name);
            await create.ExecuteNonQueryAsync();
        }
        catch (SqlException)
        {
            // Hosted servers may not allow this; connecting below reports what is wrong.
        }
    }

    public static async Task Run()
    {
        await CreateDatabase();
        await using var db = await new Database().Open();

        async Task Execute(string text, SqlTransaction? transaction = null, string? id = null)
        {
            await using var command = new SqlCommand(text, db, transaction) { CommandTimeout = 0 };
            if (id is not null) command.Parameters.AddWithValue("@id", id);
            await command.ExecuteNonQueryAsync();
        }

        // A second run waits here until the first finishes. Released when the connection closes.
        await Execute("exec sp_getapplock @Resource = 'migrate', @LockMode = 'Exclusive', @LockOwner = 'Session', @LockTimeout = -1");
        await Execute("if object_id('schema_migrations') is null create table schema_migrations "
            + "(id nvarchar(200) primary key, applied_at datetime2 not null default sysutcdatetime())");

        var applied = new HashSet<string>();
        await using (var command = new SqlCommand("select id from schema_migrations", db))
        await using (var rows = await command.ExecuteReaderAsync())
            while (await rows.ReadAsync()) applied.Add(rows.GetString(0));

        var count = 0;
        foreach (var script in Scripts().Where(script => !applied.Contains(script.Id)))
        {
            await using var transaction = (SqlTransaction)await db.BeginTransactionAsync();
            try
            {
                // GO on its own line separates batches, as in SQL Server's own tools.
                var batches = Regex.Split(await File.ReadAllTextAsync(script.File), @"^\s*GO\s*;?\s*$",
                    RegexOptions.Multiline | RegexOptions.IgnoreCase);
                foreach (var batch in batches.Where(batch => batch.Trim() != "")) await Execute(batch, transaction);
                await Execute("insert into schema_migrations (id) values (@id)", transaction, script.Id);
                await transaction.CommitAsync();
            }
            catch (SqlException error)
            {
                throw new InvalidOperationException($"{script.Id} failed: {error.Message}", error);
            }
            Console.WriteLine($"applied {script.Id}");
            count++;
        }
        Console.WriteLine(count > 0 ? $"Done: {count} applied." : "Up to date.");
    }
}
