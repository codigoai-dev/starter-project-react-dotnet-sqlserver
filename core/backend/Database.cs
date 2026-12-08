using Microsoft.Data.SqlClient;

namespace Core.Backend;

/// <summary>
/// await using var db = await database.Open(); then SqlCommand with @parameters. Never build SQL from input.
/// </summary>
public class Database
{
    public static string ConnectionString =>
        Environment.GetEnvironmentVariable("DATABASE_URL") ?? "Server=localhost;Database=app";

    public async Task<SqlConnection> Open(CancellationToken cancel = default)
    {
        var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync(cancel);
        return connection;
    }
}
