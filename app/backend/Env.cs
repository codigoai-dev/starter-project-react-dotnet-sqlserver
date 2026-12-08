namespace App.Backend;

/// <summary>Loads .env into the environment, without overriding what is already set.</summary>
static class Env
{
    public static void Load(string file)
    {
        if (!File.Exists(file)) return;
        foreach (var line in File.ReadAllLines(file))
        {
            var at = line.IndexOf('=');
            if (at < 1 || line.TrimStart().StartsWith('#')) continue;
            var name = line[..at].Trim();
            if (Environment.GetEnvironmentVariable(name) is null)
                Environment.SetEnvironmentVariable(name, line[(at + 1)..].Trim().Trim('"', '\''));
        }
    }
}
