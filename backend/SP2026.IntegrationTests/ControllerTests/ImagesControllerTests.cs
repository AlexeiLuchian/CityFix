using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using FluentAssertions;
using SP2026.IntegrationTests.Common;
using SP2026.Infrastructure.Repositories.Interfaces;
using Xunit;


namespace SP2026.IntegrationTests.ControllerTests;

public class ImagesControllerTests(IntegrationTestFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetImage_Authenticated_ReturnsExpectedJpegBytes()
    {
        const string blobName = "someblobname";
        var expectedBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xDB, 0xFF, 0xD9 };

        var blobRepository = Scope.ServiceProvider.GetRequiredService<IBlobRepository>();
        using var imageStream = new MemoryStream(expectedBytes);
        var file = new FormFile(imageStream, 0, imageStream.Length, "file", blobName)
        {
            Headers = new HeaderDictionary(),
            ContentType = "image/jpeg"
        };
        await blobRepository.UploadImageAsync(blobName, file);

        var response = await HttpClient.GetAsync($"/api/images/{blobName}");
        response.EnsureSuccessStatusCode();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("image/jpeg");

        var bytes = await response.Content.ReadAsByteArrayAsync();
        bytes.Should().Equal(expectedBytes);
    }

    [Fact]
    public async Task GetImage_Anonymous_ReturnsUnauthorized()
    {
        var anon = CreateAnonymousClient();
        var response = await anon.GetAsync("/api/images/someblobname");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}

