using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using SP2026.IntegrationTests.Common;
using Xunit;


namespace SP2026.IntegrationTests.ControllerTests;

public class CategoriesControllerTests(IntegrationTestFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetCategories_WithAuth_ReturnsOk()
    {
        var response = await HttpClient.GetAsync("/api/categories");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().StartWith("application/json");
    }

    [Fact]
    public async Task GetCategories_WithAuth_ReturnsExactExpectedCategories()
    {
        var response = await HttpClient.GetAsync("/api/categories");
        response.EnsureSuccessStatusCode();

        var categories = await response.Content.ReadFromJsonAsync<List<CategoryDto>>();

        categories.Should().NotBeNull();
        categories!.Should().HaveCount(6);
        categories.Should().OnlyContain(c => c.Id > 0);
        categories.Select(c => c.Id).Distinct().Should().HaveCount(6);

        var names = categories.Select(c => c.Name).ToArray();
        names.Should().BeEquivalentTo(["Roads", "Lighting", "Sanitation", "Parks", "Signage", "Water"]);
        categories.Should().OnlyContain(c => !string.IsNullOrWhiteSpace(c.Name));
    }

    [Fact]
    public async Task GetCategories_WithoutAuth_ReturnsUnauthorized()
    {
        var anonymousClient = CreateAnonymousClient();

        var response = await anonymousClient.GetAsync("/api/categories");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private class CategoryDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}