using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration.UserSecrets;
using Microsoft.Extensions.DependencyInjection;
using Respawn;
using SP2026.Infrastructure;
using System.Data.Common;
using System.Linq;
using System.Net.Http.Json;
using Xunit;

namespace SP2026.IntegrationTests.Common;

public class IntegrationTestFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private DbConnection _dbConnection = null!;
    private Respawner _respawner = null!;

    protected virtual bool UseMockBlobRepository => true;

    public string ConnectionString { get; set; } =
        "Server=(localdb)\\MSSQLLocalDB;Database=SP2026_DB_Copy;Trusted_Connection=True;TrustServerCertificate=True";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<MyDbContext>));

            if (descriptor != null)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<MyDbContext>(options =>
            {
                options.UseSqlServer(ConnectionString);
            });

            if (UseMockBlobRepository)
            {
                var blobDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(SP2026.Infrastructure.Repositories.Interfaces.IBlobRepository));
                if (blobDescriptor != null) services.Remove(blobDescriptor);
                services.AddSingleton<SP2026.Infrastructure.Repositories.Interfaces.IBlobRepository, SP2026.IntegrationTests.Common.TestBlobRepository>();
            }
        });
    }

    public HttpClient AuthenticatedClient { get; private set; } = null!;

    public Guid TestUserId { get; private set; }

    public async Task InitializeAsync()
    {
        using (var migrateScope = Services.CreateScope())
        {
            var migrateDb = migrateScope.ServiceProvider.GetRequiredService<MyDbContext>();
            await migrateDb.Database.EnsureDeletedAsync();
            await migrateDb.Database.MigrateAsync();
        }

        _dbConnection = new SqlConnection(ConnectionString);
        await _dbConnection.OpenAsync();

        _respawner = await Respawner.CreateAsync(_dbConnection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.SqlServer,
            SchemasToInclude = new[] { "dbo" },
            TablesToIgnore = new[] { new Respawn.Graph.Table("dbo", "Users") }
        });

        AuthenticatedClient = CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        await AuthHelper.AuthenticateAsync(AuthenticatedClient);

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MyDbContext>();
        var user = await db.Users.SingleAsync(u => u.Email == AuthHelper.TestEmail);
        TestUserId = user.Id;
    }

    public CookieHandlingHttpClient CreateClientWithCookies()
    {
        return new CookieHandlingHttpClient(CreateClient());
    }

    public async Task ResetDatabaseAsync()
    {
        await _respawner.ResetAsync(_dbConnection);
    }

    public new async Task DisposeAsync()
    {
        await _dbConnection.CloseAsync();
    }
}

public class CookieHandlingHttpClient
{
    private readonly HttpClient _innerClient;
    private readonly Dictionary<string, string> _cookies = new();

    public CookieHandlingHttpClient(HttpClient innerClient)
    {
        _innerClient = innerClient ?? throw new ArgumentNullException(nameof(innerClient));
    }

    public async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken = default)
    {
        if (_cookies.Count > 0)
        {
            var cookieHeader = string.Join("; ", _cookies.Select(kvp => $"{kvp.Key}={kvp.Value}"));
            request.Headers.Add("Cookie", cookieHeader);
        }

        var response = await _innerClient.SendAsync(request, cancellationToken);

        if (response.Headers.TryGetValues("Set-Cookie", out var setCookies))
        {
            foreach (var setCookie in setCookies)
            {
                var parts = setCookie.Split(';');
                if (parts.Length > 0)
                {
                    var cookiePart = parts[0].Trim();
                    var cookieKeyValue = cookiePart.Split('=');
                    if (cookieKeyValue.Length == 2)
                    {
                        _cookies[cookieKeyValue[0].Trim()] = cookieKeyValue[1].Trim();
                    }
                }
            }
        }

        return response;
    }

    public async Task<T?> GetFromJsonAsync<T>(string? requestUri, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);
        var response = await SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
    }

    public async Task<HttpResponseMessage> PostAsJsonAsync<T>(string? requestUri, T value, CancellationToken cancellationToken = default)
    {
        // Add retry logic for login endpoint to handle rate limiting
        if (requestUri?.Contains("/api/auth/login") == true)
        {
            return await PostWithRetryAsync(requestUri, value, cancellationToken);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, requestUri)
        {
            Content = JsonContent.Create(value)
        };
        return await SendAsync(request, cancellationToken);
    }

    private async Task<HttpResponseMessage> PostWithRetryAsync<T>(string requestUri, T value, CancellationToken cancellationToken, int maxRetries = 5)
    {
        int retryCount = 0;
        int delayMs = 300;

        while (retryCount <= maxRetries)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, requestUri)
            {
                Content = JsonContent.Create(value)
            };

            var response = await SendAsync(request, cancellationToken);

            // If successful, return immediately
            if (response.IsSuccessStatusCode)
            {
                return response;
            }

            // If 429 (Too Many Requests), wait and retry
            if ((int)response.StatusCode == 429)
            {
                retryCount++;
                if (retryCount <= maxRetries)
                {
                    response.Dispose();
                    await Task.Delay(delayMs, cancellationToken);
                    delayMs = (int)(delayMs * 1.5); // Exponential backoff
                }
                else
                {
                    return response; // Return last 429 response
                }
            }
            else
            {
                return response; // Return non-429 response
            }
        }

        // Shouldn't reach here
        using var finalRequest = new HttpRequestMessage(HttpMethod.Post, requestUri)
        {
            Content = JsonContent.Create(value)
        };
        return await SendAsync(finalRequest, cancellationToken);
    }

    public async Task<HttpResponseMessage> GetAsync(string? requestUri, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);
        return await SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> PostAsync(string? requestUri, HttpContent? content, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, requestUri)
        {
            Content = content
        };
        return await SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> DeleteAsync(string? requestUri, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, requestUri);
        return await SendAsync(request, cancellationToken);
    }
}

[CollectionDefinition("IntegrationTests")]
public class IntegrationTestCollection : ICollectionFixture<IntegrationTestFactory> { }