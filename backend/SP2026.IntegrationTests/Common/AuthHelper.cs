using System.Net.Http.Json;

namespace SP2026.IntegrationTests.Common;

public class AuthTokens
{
    public string? AccessToken { get; set; }
    public string? RefreshToken { get; set; }
}

public static class AuthHelper
{
    public const string TestEmail = "integration.test@cityfix.local";
    public const string TestPassword = "TestPassword123!";
    private const string TestName = "IntegrationTester";

    // Returns extracted tokens from Set-Cookie headers (if any). Existing callers ignore the return value.
    public static async Task<AuthTokens> AuthenticateAsync(HttpClient client)
    {
        var register = new
        {
            Name = TestName,
            Email = TestEmail,
            Password = TestPassword
        };

        await client.PostAsJsonAsync("/api/auth/register", register);

        return await LoginAsync(client, TestEmail, TestPassword);
    }

    public static async Task<AuthTokens> LoginAsync(HttpClient client, string email, string password)
    {
        var login = new
        {
            Email = email,
            Password = password
        };

        var response = await client.PostAsJsonAsync("/api/auth/login", login);
        response.EnsureSuccessStatusCode();

        return ReadTokens(response);
    }

    private static AuthTokens ReadTokens(HttpResponseMessage response)
    {
        string? access = null;
        string? refresh = null;
        if (response.Headers.TryGetValues("Set-Cookie", out var setCookies))
        {
            foreach (var sc in setCookies)
            {
                if (sc.StartsWith("X-Access-Token="))
                {
                    access = ExtractCookieValue(sc, "X-Access-Token");
                }
                else if (sc.StartsWith("X-Refresh-Token="))
                {
                    refresh = ExtractCookieValue(sc, "X-Refresh-Token");
                }
            }
        }

        return new AuthTokens { AccessToken = access, RefreshToken = refresh };
    }

    private static string? ExtractCookieValue(string setCookieHeader, string cookieName)
    {
        // e.g. "X-Refresh-Token=thetokenvalue; path=/; httponly; secure"
        var prefix = cookieName + "=";
        var start = setCookieHeader.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
        if (start < 0) return null;
        start += prefix.Length;
        var end = setCookieHeader.IndexOf(';', start);
        if (end < 0) end = setCookieHeader.Length;
        return setCookieHeader[start..end];
    }
}
