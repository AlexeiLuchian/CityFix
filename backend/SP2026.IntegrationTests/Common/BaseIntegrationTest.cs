using Microsoft.Extensions.DependencyInjection;
using SP2026.Infrastructure;
using Xunit;

namespace SP2026.IntegrationTests.Common;

[Collection("IntegrationTests")]
public abstract class BaseIntegrationTest : IAsyncLifetime
{
    protected readonly IntegrationTestFactory Factory;
    protected readonly HttpClient HttpClient;
    protected readonly IServiceScope Scope;
    protected readonly MyDbContext DbContext;

    protected BaseIntegrationTest(IntegrationTestFactory factory)
    {
        Factory = factory;
        HttpClient = factory.AuthenticatedClient;
        Scope = factory.Services.CreateScope();
        DbContext = Scope.ServiceProvider.GetRequiredService<MyDbContext>();
    }

    protected HttpClient CreateAnonymousClient() => Factory.CreateClient();

    public async Task InitializeAsync()
    {
        await DbContext.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await Factory.ResetDatabaseAsync();
        Scope.Dispose();
    }
}