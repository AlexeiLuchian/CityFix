using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using SP2026.Infrastructure.Entities;
using SP2026.IntegrationTests.Common;
using Xunit;

namespace SP2026.IntegrationTests.ControllerTests;

public class UsersControllerTests(IntegrationTestFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetMe_Authenticated_ReturnsOkWithUser()
    {
        var response = await HttpClient.GetAsync($"/api/users/me?userId={Factory.TestUserId}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var obj = await response.Content.ReadFromJsonAsync<JsonElement>();
        Guid.Parse(obj.GetProperty("id").GetString()!).Should().Be(Factory.TestUserId);
    }

    [Fact]
    public async Task GetMe_ReturnsExpectedFields()
    {
        // read expected user from DB
        var expected = await DbContext.Users.FindAsync(Factory.TestUserId);
        expected.Should().NotBeNull();

        var response = await HttpClient.GetAsync($"/api/users/me?userId={Factory.TestUserId}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var obj = await response.Content.ReadFromJsonAsync<JsonElement>();
        obj.GetProperty("name").GetString().Should().Be(expected!.Name);
        obj.GetProperty("email").GetString().Should().Be(expected.Email);
        obj.GetProperty("isAdmin").GetBoolean().Should().Be(expected.IsAdmin);
    }

    [Fact]
    public async Task GetMe_Anonymous_ReturnsUnauthorized()
    {
        var anon = CreateAnonymousClient();
        var response = await anon.GetAsync($"/api/users/me?userId={Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetMe_NonExisting_ReturnsBadRequest()
    {
        var response = await HttpClient.GetAsync($"/api/users/me?userId={Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetAll_NonAdmin_ReturnsForbidden()
    {
        var response = await HttpClient.GetAsync("/api/users");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetAll_Admin_ReturnsUsersAndFlags()
    {
        var adminClient = Factory.CreateClient();
        var tokens = await AuthHelper.LoginAsync(adminClient, "admin@example.com", "ChangeMeDemoAdmin1!");

        var request = new HttpRequestMessage(HttpMethod.Get, "/api/users");
        request.Headers.Add("Cookie", $"X-Access-Token={tokens.AccessToken}; X-Refresh-Token={tokens.RefreshToken}");

        var response = await adminClient.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var users = await response.Content.ReadFromJsonAsync<List<JsonElement>>();
        users.Should().NotBeNull();
        users!.Should().NotBeEmpty();
        users.Should().Contain(u => u.GetProperty("email").GetString() == AuthHelper.TestEmail);
        users.Should().Contain(u => u.GetProperty("email").GetString() == "admin@example.com" && u.GetProperty("isAdmin").GetBoolean());
    }

    [Fact]
    public async Task SetAdmin_AdminCanPromoteUser()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = $"user-{Guid.NewGuid():N}".Substring(0, 12),
            Email = $"setadmin+{Guid.NewGuid():N}@cityfix.local",
            HashPassword = "hash",
            IsAdmin = false
        };

        DbContext.Users.Add(user);
        await DbContext.SaveChangesAsync();

        var adminClient = Factory.CreateClient();
        var tokens = await AuthHelper.LoginAsync(adminClient, "admin@example.com", "ChangeMeDemoAdmin1!");

        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/users/{user.Id}/admin")
        {
            Content = JsonContent.Create(new { IsAdmin = true })
        };
        request.Headers.Add("Cookie", $"X-Access-Token={tokens.AccessToken}; X-Refresh-Token={tokens.RefreshToken}");

        var response = await adminClient.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var persisted = await DbContext.Users.AsNoTracking().SingleAsync(u => u.Id == user.Id);
        persisted.IsAdmin.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteUser_AdminCanDeleteUser()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = $"deluser-{Guid.NewGuid():N}"[..12],
            Email = $"delete+{Guid.NewGuid():N}@cityfix.local",
            HashPassword = "hash",
            IsAdmin = false
        };

        DbContext.Users.Add(user);
        await DbContext.SaveChangesAsync();

        var adminClient = Factory.CreateClient();
        var tokens = await AuthHelper.LoginAsync(adminClient, "admin@example.com", "ChangeMeDemoAdmin1!");

        var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/users/{user.Id}");
        request.Headers.Add("Cookie", $"X-Access-Token={tokens.AccessToken}; X-Refresh-Token={tokens.RefreshToken}");

        var response = await adminClient.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var persisted = await DbContext.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == user.Id);
        persisted.Should().BeNull();
    }
}

