namespace App.Backend;

/// <summary>Who is signed in. Return an object with only fields safe to send to the browser. Call your login feature here.</summary>
static class Session
{
    public static Task<object?> User(HttpContext context) => Task.FromResult<object?>(null);
}
