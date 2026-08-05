using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using SP2026.Business.Models;
using SP2026.Infrastructure.Entities;
using SP2026.Infrastructure.Enums;
using SP2026.IntegrationTests.Common;
using Xunit;

namespace SP2026.IntegrationTests.ControllerTests;

public class AdminControllerTests(IntegrationTestFactory factory) : BaseIntegrationTest(factory)
{
    private static void ApplyAuthCookies(HttpRequestMessage request, AuthTokens tokens)
    {
        request.Headers.Add("Cookie", $"X-Access-Token={tokens.AccessToken}; X-Refresh-Token={tokens.RefreshToken}");
    }

    [Fact]
    public async Task GetStats_Admin_ReturnsExpectedCounts()
    {
        await DbContext.StatusHistories.ExecuteDeleteAsync();
        await DbContext.Comments.ExecuteDeleteAsync();
        await DbContext.Images.ExecuteDeleteAsync();
        await DbContext.Reports.ExecuteDeleteAsync();

        var initialUsers = await DbContext.Users.CountAsync();

        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = "StatsUser",
            Email = $"stats+{Guid.NewGuid():N}@cityfix.local",
            HashPassword = "hash"
        };
        DbContext.Users.Add(user);

        var report1 = new Report
        {
            Id = Guid.NewGuid(),
            Title = "Resolved report",
            Location = "Center",
            Description = "Resolved issue",
            Category = CategoryEnum.Roads,
            Status = StatusEnum.Resolved,
            UserId = user.Id,
            CreatedAt = DateTime.UtcNow.Date.AddDays(-1)
        };

        var report2 = new Report
        {
            Id = Guid.NewGuid(),
            Title = "In progress report",
            Location = "North",
            Description = "Still open",
            Category = CategoryEnum.Lighting,
            Status = StatusEnum.InProgress,
            UserId = user.Id,
            CreatedAt = DateTime.UtcNow.Date
        };

        DbContext.Reports.AddRange(report1, report2);
        await DbContext.SaveChangesAsync();

        var adminClient = Factory.CreateClient();
        var tokens = await AuthHelper.LoginAsync(adminClient, "admin@example.com", "ChangeMeDemoAdmin1!");

        var request = new HttpRequestMessage(HttpMethod.Get, "/api/admin/stats");
        ApplyAuthCookies(request, tokens);

        var response = await adminClient.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var stats = await response.Content.ReadFromJsonAsync<JsonElement>();
        stats.GetProperty("totalReports").GetInt32().Should().Be(2);
        stats.GetProperty("totalUsers").GetInt32().Should().Be(initialUsers + 1);
        stats.GetProperty("resolvedReports").GetInt32().Should().Be(1);
        stats.GetProperty("resolutionRate").GetDouble().Should().Be(50.0);
        stats.GetProperty("byStatus").GetProperty("Resolved").GetInt32().Should().Be(1);
        stats.GetProperty("byStatus").GetProperty("InProgress").GetInt32().Should().Be(1);
        stats.GetProperty("byCategory").GetProperty("Roads").GetInt32().Should().Be(1);
        stats.GetProperty("byCategory").GetProperty("Lighting").GetInt32().Should().Be(1);
    }
}
