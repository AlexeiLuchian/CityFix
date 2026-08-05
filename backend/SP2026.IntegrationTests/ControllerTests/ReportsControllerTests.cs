using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using SP2026.Business.Models;
using SP2026.Infrastructure.Entities;
using SP2026.Infrastructure.Enums;
using SP2026.IntegrationTests.Common;
using Xunit;

namespace SP2026.IntegrationTests.ControllerTests;

public class ReportsControllerTests(IntegrationTestFactory factory) : BaseIntegrationTest(factory)
{
    // 1. GET api/Reports - 200 authenticated, 401 anonymous
    [Fact]
    public async Task GetReports_Authenticated_ReturnsOk()
    {
        var initialCount = await DbContext.Reports.CountAsync();

        // seed 2 reports
        var r1 = new Report { Id = Guid.NewGuid(), Title = "Pothole", Location = "Main St", Description = "Big pothole", Category = CategoryEnum.Roads, Status = StatusEnum.Submitted, UserId = Factory.TestUserId, CreatedAt = DateTime.UtcNow };
        var r2 = new Report { Id = Guid.NewGuid(), Title = "No Light", Location = "2nd Ave", Description = "Streetlight out", Category = CategoryEnum.Lighting, Status = StatusEnum.InProgress, UserId = Factory.TestUserId, CreatedAt = DateTime.UtcNow };
        DbContext.Reports.AddRange(r1, r2);
        await DbContext.SaveChangesAsync();

        var response = await HttpClient.GetAsync("/api/Reports?page=1&pageSize=10");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var page = await response.Content.ReadFromJsonAsync<SP2026.Business.Models.PagedResult<SP2026.Business.Models.ReportModel>>(new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        });
        page.Should().NotBeNull();
        page!.TotalCount.Should().Be(initialCount + 2);
        page.Page.Should().Be(1);
        page.PageSize.Should().Be(10);
        page.TotalPages.Should().Be(1);
        page.Items.Should().HaveCount(Math.Min(initialCount + 2, 10));
        page.Items.Should().ContainSingle(r => r.Title == r1.Title && r.Category == r1.Category && r.Status == r1.Status);
        page.Items.Should().ContainSingle(r => r.Title == r2.Title && r.Category == r2.Category && r.Status == r2.Status);
    }

    [Fact]
    public async Task GetReports_WithFiltersAndPagination_ReturnsExpected()
    {
        // seed 5 reports with varying categories and titles
        var now = DateTime.UtcNow;
        var reports = new List<Report>();
        for (int i = 0; i < 5; i++)
        {
            reports.Add(new Report
            {
                Id = Guid.NewGuid(),
                Title = i % 2 == 0 ? "Alpha" : "Beta",
                Location = i % 2 == 0 ? "North" : "South",
                Description = "D",
                Category = i % 2 == 0 ? CategoryEnum.Roads : CategoryEnum.Signage,
                Status = i % 3 == 0 ? StatusEnum.Submitted : StatusEnum.InProgress,
                UserId = Factory.TestUserId,
                CreatedAt = now.AddMinutes(i)
            });
        }

        DbContext.Reports.AddRange(reports);
        await DbContext.SaveChangesAsync();

        // Request page 1 pageSize 2 with filter Category=Roads and keyword Alpha
        var response = await HttpClient.GetAsync("/api/Reports?category=Roads&keyword=Alpha&page=1&pageSize=2");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var page = await response.Content.ReadFromJsonAsync<SP2026.Business.Models.PagedResult<SP2026.Business.Models.ReportModel>>(new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        });

        page.Should().NotBeNull();
        page!.Items.Should().NotBeNull();
        // all returned items should match the filter
        foreach (var item in page.Items)
        {
            item.Category.Should().Be(CategoryEnum.Roads);
            item.Title.Should().Contain("Alpha");
        }
    }

    [Fact]
    public async Task GetReports_SortByRelevance_ReturnsMostCommentedFirst()
    {
        var top = new Report { Id = Guid.NewGuid(), Title = "Top", Location = "L1", Description = "D1", Category = CategoryEnum.Roads, Status = StatusEnum.Submitted, UserId = Factory.TestUserId, CreatedAt = DateTime.UtcNow.AddMinutes(-2) };
        var mid = new Report { Id = Guid.NewGuid(), Title = "Mid", Location = "L2", Description = "D2", Category = CategoryEnum.Roads, Status = StatusEnum.Submitted, UserId = Factory.TestUserId, CreatedAt = DateTime.UtcNow.AddMinutes(-1) };
        var low = new Report { Id = Guid.NewGuid(), Title = "Low", Location = "L3", Description = "D3", Category = CategoryEnum.Roads, Status = StatusEnum.Submitted, UserId = Factory.TestUserId, CreatedAt = DateTime.UtcNow };

        DbContext.Reports.AddRange(top, mid, low);
        DbContext.Comments.AddRange(
            new Comment { Id = Guid.NewGuid(), Content = "c1", ReportId = top.Id, CreatedAt = DateTime.UtcNow },
            new Comment { Id = Guid.NewGuid(), Content = "c2", ReportId = top.Id, CreatedAt = DateTime.UtcNow },
            new Comment { Id = Guid.NewGuid(), Content = "c3", ReportId = top.Id, CreatedAt = DateTime.UtcNow },
            new Comment { Id = Guid.NewGuid(), Content = "c4", ReportId = top.Id, CreatedAt = DateTime.UtcNow },
            new Comment { Id = Guid.NewGuid(), Content = "c5", ReportId = top.Id, CreatedAt = DateTime.UtcNow },
            new Comment { Id = Guid.NewGuid(), Content = "c6", ReportId = mid.Id, CreatedAt = DateTime.UtcNow },
            new Comment { Id = Guid.NewGuid(), Content = "c7", ReportId = mid.Id, CreatedAt = DateTime.UtcNow },
            new Comment { Id = Guid.NewGuid(), Content = "c8", ReportId = mid.Id, CreatedAt = DateTime.UtcNow },
            new Comment { Id = Guid.NewGuid(), Content = "c9", ReportId = mid.Id, CreatedAt = DateTime.UtcNow },
            new Comment { Id = Guid.NewGuid(), Content = "c10", ReportId = low.Id, CreatedAt = DateTime.UtcNow },
            new Comment { Id = Guid.NewGuid(), Content = "c11", ReportId = low.Id, CreatedAt = DateTime.UtcNow },
            new Comment { Id = Guid.NewGuid(), Content = "c12", ReportId = low.Id, CreatedAt = DateTime.UtcNow });
        await DbContext.SaveChangesAsync();

        var response = await HttpClient.GetAsync("/api/Reports?sortBy=relevance&page=1&pageSize=10");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var page = await response.Content.ReadFromJsonAsync<SP2026.Business.Models.PagedResult<SP2026.Business.Models.ReportModel>>(new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        });

        page.Should().NotBeNull();
        page!.Items.Should().NotBeEmpty();
        page.Items.First().Title.Should().Be("Top");
        page.Items.First().CommentsCount.Should().Be(5);
        page.Items.Skip(1).First().Title.Should().Be("Mid");
        page.Items.Skip(2).First().Title.Should().Be("Low");
    }

    [Fact]
    public async Task GetReports_Anonymous_ReturnsUnauthorized()
    {
        var anon = CreateAnonymousClient();
        var response = await anon.GetAsync("/api/Reports");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetReportsOData_ReturnsProjectedResults()
    {
        var baseTime = DateTime.UtcNow.AddYears(1);
        var older = new Report { Id = Guid.NewGuid(), Title = "Older", Location = "L1", Description = "D1", Category = CategoryEnum.Roads, Status = StatusEnum.Submitted, UserId = Factory.TestUserId, CreatedAt = baseTime.AddMinutes(-10) };
        var newer = new Report { Id = Guid.NewGuid(), Title = "Newer", Location = "L2", Description = "D2", Category = CategoryEnum.Lighting, Status = StatusEnum.InProgress, UserId = Factory.TestUserId, CreatedAt = baseTime };
        DbContext.Reports.AddRange(older, newer);
        await DbContext.SaveChangesAsync();

        var response = await HttpClient.GetAsync("/api/Reports/odata?$top=1&$orderby=CreatedAt%20desc");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var payload = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>(new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        });

        payload.ValueKind.Should().Be(System.Text.Json.JsonValueKind.Array);
        payload.GetArrayLength().Should().Be(1);

        var first = payload.EnumerateArray().Single();
        var title = first.EnumerateObject().Single(p => p.Name.Equals("title", StringComparison.OrdinalIgnoreCase)).Value.GetString();
        var category = first.EnumerateObject().Single(p => p.Name.Equals("category", StringComparison.OrdinalIgnoreCase)).Value.GetString();
        var status = first.EnumerateObject().Single(p => p.Name.Equals("status", StringComparison.OrdinalIgnoreCase)).Value.GetString();

        title.Should().Be("Newer");
        category.Should().Be("Lighting");
        status.Should().Be("InProgress");
    }

    // 2. GET api/Reports/{id}
    [Fact]
    public async Task GetReport_ById_ReturnsOk()
    {
        var report = new Report { Id = Guid.NewGuid(), Title = "Tree down", Location = "Park", Description = "Fallen tree", Category = CategoryEnum.Parks, Status = StatusEnum.Submitted, UserId = Factory.TestUserId, CreatedAt = DateTime.UtcNow };
        report.Images.Add(new Image { Id = Guid.NewGuid(), Path = "/tree.jpg", BlobName = "tree", ReportId = report.Id });
        report.Comments.Add(new Comment { Id = Guid.NewGuid(), Content = "Please fix", ReportId = report.Id, CreatedAt = DateTime.UtcNow });
        DbContext.Reports.Add(report);
        await DbContext.SaveChangesAsync();

        var response = await HttpClient.GetAsync($"/api/Reports/{report.Id}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var obj = await response.Content.ReadFromJsonAsync<ReportModel>(new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        });
        obj.Should().NotBeNull();
        obj!.Title.Should().Be(report.Title);
        obj.Location.Should().Be(report.Location);
        obj.Description.Should().Be(report.Description);
        obj.Category.Should().Be(report.Category);
        obj.Status.Should().Be(report.Status);
        obj.UserId.Should().Be(report.UserId);
        obj.MainImageUrl.Should().Be("/tree.jpg");
        obj.CommentsCount.Should().Be(1);
    }

    [Fact]
    public async Task GetReport_NonExisting_ReturnsNotFound()
    {
        var response = await HttpClient.GetAsync($"/api/Reports/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetReport_Anonymous_ReturnsUnauthorized()
    {
        var anon = CreateAnonymousClient();
        var response = await anon.GetAsync($"/api/Reports/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // 3. POST api/Reports (create)
    [Fact]
    public async Task CreateReport_Valid_ReturnsCreated_AndPersisted()
    {
        var model = new ReportModel
        {
            Title = "New Issue",
            Location = "Center",
            Description = "Description here",
            Category = CategoryEnum.Signage,
            Status = StatusEnum.Submitted,
            CreatedAt = DateTime.UtcNow
        };

        var response = await HttpClient.PostAsJsonAsync("/api/Reports", model);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var created = await response.Content.ReadFromJsonAsync<ReportModel>(new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        });
        created.Should().NotBeNull();
        created!.Title.Should().Be(model.Title);
        created.Status.Should().Be(StatusEnum.Submitted);
        created.UserId.Should().Be(Factory.TestUserId);
        created.Id.Should().NotBeNull();

        // verify persisted
        var persisted = await DbContext.Reports.SingleOrDefaultAsync(r => r.Title == model.Title && r.UserId == Factory.TestUserId);
        persisted.Should().NotBeNull();
        persisted!.Status.Should().Be(StatusEnum.Submitted);
        persisted.CreatedAt.Should().NotBe(default);
    }

    [Fact]
    public async Task CreateReport_Invalid_ReturnsBadRequest()
    {
        // missing required Title
        var bad = new { Location = "Nowhere" };
        var response = await HttpClient.PostAsJsonAsync("/api/Reports", bad);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateReport_Anonymous_ReturnsUnauthorized()
    {
        var anon = CreateAnonymousClient();
        var response = await anon.PostAsJsonAsync("/api/Reports", new { Title = "x" });
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // 4. GET api/Reports/{id}/comments
    [Fact]
    public async Task GetComments_ReturnsOk()
    {
        var report = new Report { Id = Guid.NewGuid(), Title = "WithComments", Location = "L", Description = "D", Category = CategoryEnum.Water, Status = StatusEnum.Submitted, UserId = Factory.TestUserId, CreatedAt = DateTime.UtcNow };
        var comment = new Comment { Id = Guid.NewGuid(), Content = "Hello", ReportId = report.Id, CreatedAt = DateTime.UtcNow };
        DbContext.Reports.Add(report);
        DbContext.Comments.Add(comment);
        await DbContext.SaveChangesAsync();

        var response = await HttpClient.GetAsync($"/api/Reports/{report.Id}/comments");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var comments = await response.Content.ReadFromJsonAsync<IEnumerable<CommentModel>>(new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
        comments.Should().NotBeNull();
        comments!.Should().ContainSingle(c => c.Content == comment.Content);
    }

    [Fact]
    public async Task GetComments_Anonymous_ReturnsUnauthorized()
    {
        var anon = CreateAnonymousClient();
        var response = await anon.GetAsync($"/api/Reports/{Guid.NewGuid()}/comments");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // 5. GET api/Reports/{id}/images
    [Fact]
    public async Task GetImages_ReturnsOk()
    {
        var report = new Report { Id = Guid.NewGuid(), Title = "WithImages", Location = "L", Description = "D", Category = CategoryEnum.Sanitation, Status = StatusEnum.Submitted, UserId = Factory.TestUserId, CreatedAt = DateTime.UtcNow };
        var img = new Image { Id = Guid.NewGuid(), Path = "/p.jpg", BlobName = "b", ReportId = report.Id };
        DbContext.Reports.Add(report);
        DbContext.Images.Add(img);
        await DbContext.SaveChangesAsync();

        var response = await HttpClient.GetAsync($"/api/Reports/{report.Id}/images");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var images = await response.Content.ReadFromJsonAsync<IEnumerable<ImageModel>>(new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
        images.Should().NotBeNull();
        images!.Should().Contain(i => i.BlobName == img.BlobName);
    }

    [Fact]
    public async Task GetImages_Anonymous_ReturnsUnauthorized()
    {
        var anon = CreateAnonymousClient();
        var response = await anon.GetAsync($"/api/Reports/{Guid.NewGuid()}/images");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // 6. PUT api/Reports/{id}
    [Fact]
    public async Task UpdateReport_Owner_ReturnsNoContent_AndPersists()
    {
        var report = new Report { Id = Guid.NewGuid(), Title = "ToUpdate", Location = "L", Description = "D", Category = CategoryEnum.Water, Status = StatusEnum.Submitted, UserId = Factory.TestUserId, CreatedAt = DateTime.UtcNow };
        DbContext.Reports.Add(report);
        await DbContext.SaveChangesAsync();

        var model = new ReportModel { Title = "UpdatedTitle", Location = report.Location, Description = report.Description, Category = report.Category, Status = report.Status, CreatedAt = report.CreatedAt };
        var response = await HttpClient.PutAsJsonAsync($"/api/Reports/{report.Id}", model);
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Query without tracking to ensure we read updated entity from the database (server uses a different DbContext instance)
        var persisted = await DbContext.Reports.AsNoTracking().SingleOrDefaultAsync(r => r.Id == report.Id);
        persisted!.Title.Should().Be("UpdatedTitle");

        // Alternatively, you can reload the tracked entity: await DbContext.Entry(report).ReloadAsync();
        // then assert on the tracked entity.

    }

    [Fact]
    public async Task UpdateReport_NotOwner_ReturnsForbidden()
    {
        var otherUserId = Guid.NewGuid();
        var otherName = "Other" + Guid.NewGuid().ToString("N").Substring(0,8);
        var otherEmail = $"other+{Guid.NewGuid():N}@example.com";
        var otherUser = new SP2026.Infrastructure.Entities.User { Id = otherUserId, Name = otherName, Email = otherEmail, HashPassword = "x" };
        DbContext.Users.Add(otherUser);

        var report = new Report { Id = Guid.NewGuid(), Title = "OtherOwner", Location = "L", Description = "D", Category = CategoryEnum.Parks, Status = StatusEnum.Submitted, UserId = otherUserId, CreatedAt = DateTime.UtcNow };
        DbContext.Reports.Add(report);
        await DbContext.SaveChangesAsync();
        var model = new ReportModel { Title = "X", Location = report.Location, Description = report.Description, Category = report.Category, Status = report.Status, CreatedAt = report.CreatedAt };
        var response = await HttpClient.PutAsJsonAsync($"/api/Reports/{report.Id}", model);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UpdateReport_NonExisting_ReturnsNotFound()
    {
        var model = new ReportModel { Title = "X", Location = "L", Description = "D", Category = CategoryEnum.Roads, Status = StatusEnum.Submitted, CreatedAt = DateTime.UtcNow };
        var response = await HttpClient.PutAsJsonAsync($"/api/Reports/{Guid.NewGuid()}", model);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateReport_Anonymous_ReturnsUnauthorized()
    {
        var anon = CreateAnonymousClient();
        var response = await anon.PutAsJsonAsync($"/api/Reports/{Guid.NewGuid()}", new { Title = "x" });
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // 7. GET api/Reports/{id}/history
    [Fact]
    public async Task GetHistory_ReturnsOk()
    {
        var report = new Report { Id = Guid.NewGuid(), Title = "H", Location = "L", Description = "D", Category = CategoryEnum.Signage, Status = StatusEnum.Submitted, UserId = Factory.TestUserId, CreatedAt = DateTime.UtcNow };
        DbContext.Reports.Add(report);
        DbContext.StatusHistories.AddRange(
            new StatusHistory { Id = Guid.NewGuid(), ReportId = report.Id, Status = StatusEnum.Submitted, ChangedAt = DateTime.UtcNow.AddMinutes(-2) },
            new StatusHistory { Id = Guid.NewGuid(), ReportId = report.Id, Status = StatusEnum.InProgress, ChangedAt = DateTime.UtcNow.AddMinutes(-1) });
        await DbContext.SaveChangesAsync();

        var response = await HttpClient.GetAsync($"/api/Reports/{report.Id}/history");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var history = await response.Content.ReadFromJsonAsync<List<StatusHistoryModel>>(new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        });

        history.Should().NotBeNull();
        history!.Should().Contain(h => h.Status == StatusEnum.Submitted && h.ReportId == report.Id);
        history.Should().Contain(h => h.Status == StatusEnum.InProgress && h.ReportId == report.Id);
    }

    [Fact]
    public async Task GetHistory_Anonymous_ReturnsUnauthorized()
    {
        var anon = CreateAnonymousClient();
        var response = await anon.GetAsync($"/api/Reports/{Guid.NewGuid()}/history");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // 8. DELETE api/Reports/{id}

    [Fact]
    public async Task DeleteReport_NonExisting_ReturnsNotFound()
    {
        var response = await HttpClient.DeleteAsync($"/api/Reports/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteReport_Owner_ReturnsNoContent_AndRemoved()
    {
        var report = new Report { Id = Guid.NewGuid(), Title = "ToDelete", Location = "L", Description = "D", Category = CategoryEnum.Roads, Status = StatusEnum.Submitted, UserId = Factory.TestUserId, CreatedAt = DateTime.UtcNow };
        var img = new Image { Id = Guid.NewGuid(), Path = "/p.jpg", BlobName = "bdel", ReportId = report.Id };
        DbContext.Reports.Add(report);
        DbContext.Images.Add(img);
        await DbContext.SaveChangesAsync();

        var response = await HttpClient.DeleteAsync($"/api/Reports/{report.Id}");
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var persisted = await DbContext.Reports.SingleOrDefaultAsync(r => r.Id == report.Id);
        persisted.Should().BeNull();

        var imagePersisted = await DbContext.Images.SingleOrDefaultAsync(i => i.Id == img.Id);
        imagePersisted.Should().BeNull();
    }

    [Fact]
    public async Task DeleteReport_Anonymous_ReturnsUnauthorized()
    {
        var anon = CreateAnonymousClient();
        var response = await anon.DeleteAsync($"/api/Reports/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // 9. POST api/Reports/{id}/comments
    [Fact]
    public async Task AddComment_ExistingReport_ReturnsCreated_AndPersisted()
    {
        var report = new Report { Id = Guid.NewGuid(), Title = "CReport", Location = "L", Description = "D", Category = CategoryEnum.Water, Status = StatusEnum.Submitted, UserId = Factory.TestUserId, CreatedAt = DateTime.UtcNow };
        DbContext.Reports.Add(report);
        await DbContext.SaveChangesAsync();

        var model = new CommentModel { Content = "Nice", CreatedAt = DateTime.UtcNow, ReportId = report.Id };
        var response = await HttpClient.PostAsJsonAsync($"/api/Reports/{report.Id}/comments", model);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var persisted = await DbContext.Comments.SingleOrDefaultAsync(c => c.Content == "Nice" && c.ReportId == report.Id);
        persisted.Should().NotBeNull();
    }

    [Fact]
    public async Task AddComment_ReportNotFound_ReturnsNotFound()
    {
        var response = await HttpClient.PostAsJsonAsync($"/api/Reports/{Guid.NewGuid()}/comments", new { Content = "x" });
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AddComment_Anonymous_ReturnsUnauthorized()
    {
        var anon = CreateAnonymousClient();
        var response = await anon.PostAsJsonAsync($"/api/Reports/{Guid.NewGuid()}/comments", new { Content = "x" });
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // 10. POST api/Reports/{id}/duplicate

    [Fact]
    public async Task DuplicateReport_NonExisting_ReturnsNotFound()
    {
        var response = await HttpClient.PostAsync($"/api/Reports/{Guid.NewGuid()}/duplicate", null);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DuplicateReport_Anonymous_ReturnsUnauthorized()
    {
        var anon = CreateAnonymousClient();
        var response = await anon.PostAsync($"/api/Reports/{Guid.NewGuid()}/duplicate", null);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DuplicateReport_Existing_ReturnsNoContent_AndCommentAdded()
    {
        var report = new Report { Id = Guid.NewGuid(), Title = "DupParent", Location = "L", Description = "D", Category = CategoryEnum.Parks, Status = StatusEnum.Submitted, UserId = Factory.TestUserId, CreatedAt = DateTime.UtcNow };
        DbContext.Reports.Add(report);
        await DbContext.SaveChangesAsync();

        var initialCount = await DbContext.Comments.CountAsync(c => c.ReportId == report.Id);

        var response = await HttpClient.PostAsync($"/api/Reports/{report.Id}/duplicate", null);
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var comment = await DbContext.Comments.SingleOrDefaultAsync(c => c.ReportId == report.Id && c.Content == "+1 (am si eu problema asta)");
        comment.Should().NotBeNull();
        (await DbContext.Comments.CountAsync(c => c.ReportId == report.Id)).Should().Be(initialCount + 1);
    }

    // 11. DELETE api/Reports/{imageId}/image

    [Fact]
    public async Task DeleteImage_NonExisting_ReturnsNotFound()
    {
        var response = await HttpClient.DeleteAsync($"/api/Reports/{Guid.NewGuid()}/image");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteImage_Anonymous_ReturnsUnauthorized()
    {
        var anon = CreateAnonymousClient();
        var response = await anon.DeleteAsync($"/api/Reports/{Guid.NewGuid()}/image");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // 12. POST api/Reports/{id}/image (multipart)
    [Fact]
    public async Task AddImage_ValidJpeg_ReturnsCreated_AndPersisted()
    {
        var report = new Report { Id = Guid.NewGuid(), Title = "UploadParent", Location = "L", Description = "D", Category = CategoryEnum.Signage, Status = StatusEnum.Submitted, UserId = Factory.TestUserId, CreatedAt = DateTime.UtcNow };
        DbContext.Reports.Add(report);
        await DbContext.SaveChangesAsync();

        // very small valid JPEG header bytes
        var jpeg = new byte[] { 0xFF, 0xD8, 0xFF, 0xDB, 0xFF, 0xD9 };
        using var content = new MultipartFormDataContent();
        var bytes = new ByteArrayContent(jpeg);
        bytes.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        content.Add(bytes, "file", "img.jpg");

        var response = await HttpClient.PostAsync($"/api/Reports/{report.Id}/image", content);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var created = await response.Content.ReadFromJsonAsync<ImageModel>(new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        created.Should().NotBeNull();
        created!.ReportId.Should().Be(report.Id);
        created.BlobName.Should().NotBeNullOrWhiteSpace();
        created.Path.Should().Be($"/images/{created.BlobName}");

        var persisted = await DbContext.Images.SingleOrDefaultAsync(i => i.ReportId == report.Id);
        persisted.Should().NotBeNull();
    }

    [Fact]
    public async Task AddImage_NonExistingReport_ReturnsNotFound()
    {
        using var content = new MultipartFormDataContent();
        var bytes = new ByteArrayContent(new byte[] { 0xFF, 0xD8, 0xFF, 0xDB, 0xFF, 0xD9 });
        bytes.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        content.Add(bytes, "file", "missing.jpg");

        var response = await HttpClient.PostAsync($"/api/Reports/{Guid.NewGuid()}/image", content);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AddImage_NoFile_ReturnsBadRequest()
    {
        var report = new Report { Id = Guid.NewGuid(), Title = "UploadParent2", Location = "L", Description = "D", Category = CategoryEnum.Signage, Status = StatusEnum.Submitted, UserId = Factory.TestUserId, CreatedAt = DateTime.UtcNow };
        DbContext.Reports.Add(report);
        await DbContext.SaveChangesAsync();

        using var content = new MultipartFormDataContent();
        var response = await HttpClient.PostAsync($"/api/Reports/{report.Id}/image", content);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task AddImage_InvalidContentType_ReturnsBadRequest()
    {
        var report = new Report { Id = Guid.NewGuid(), Title = "UploadParent3", Location = "L", Description = "D", Category = CategoryEnum.Signage, Status = StatusEnum.Submitted, UserId = Factory.TestUserId, CreatedAt = DateTime.UtcNow };
        DbContext.Reports.Add(report);
        await DbContext.SaveChangesAsync();

        var text = System.Text.Encoding.UTF8.GetBytes("not an image");
        using var content = new MultipartFormDataContent();
        var bytes = new ByteArrayContent(text);
        bytes.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");
        content.Add(bytes, "file", "file.txt");

        var response = await HttpClient.PostAsync($"/api/Reports/{report.Id}/image", content);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task AddImage_Anonymous_ReturnsUnauthorized()
    {
        var anon = CreateAnonymousClient();
        using var content = new MultipartFormDataContent();
        var bytes = new ByteArrayContent(new byte[] { 1, 2, 3 });
        bytes.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        content.Add(bytes, "file", "img.jpg");

        var response = await anon.PostAsync($"/api/Reports/{Guid.NewGuid()}/image", content);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ChangeStatus_NonAdmin_ReturnsForbidden()
    {
        var report = new Report { Id = Guid.NewGuid(), Title = "StatusForbidden", Location = "L", Description = "D", Category = CategoryEnum.Parks, Status = StatusEnum.Submitted, UserId = Factory.TestUserId, CreatedAt = DateTime.UtcNow };
        DbContext.Reports.Add(report);
        await DbContext.SaveChangesAsync();

        var response = await HttpClient.PostAsJsonAsync($"/api/Reports/{report.Id}/status", new { Status = "InProgress" });
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteComment_NonAdmin_ReturnsForbidden()
    {
        var report = new Report { Id = Guid.NewGuid(), Title = "CommentForbidden", Location = "L", Description = "D", Category = CategoryEnum.Water, Status = StatusEnum.Submitted, UserId = Factory.TestUserId, CreatedAt = DateTime.UtcNow };
        var comment = new Comment { Id = Guid.NewGuid(), Content = "Keep", ReportId = report.Id, CreatedAt = DateTime.UtcNow };
        DbContext.Reports.Add(report);
        DbContext.Comments.Add(comment);
        await DbContext.SaveChangesAsync();

        var response = await HttpClient.DeleteAsync($"/api/Reports/{report.Id}/comments/{comment.Id}");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteImage_NonOwner_ReturnsForbidden()
    {
        var otherUserId = Guid.NewGuid();
        var otherUser = new SP2026.Infrastructure.Entities.User { Id = otherUserId, Name = "ImgOther", Email = $"imgother+{Guid.NewGuid():N}@cityfix.local", HashPassword = BCrypt.Net.BCrypt.HashPassword("p"), IsAdmin = false };
        DbContext.Users.Add(otherUser);

        var report = new Report { Id = Guid.NewGuid(), Title = "ImageForbidden", Location = "L", Description = "D", Category = CategoryEnum.Sanitation, Status = StatusEnum.Submitted, UserId = otherUserId, CreatedAt = DateTime.UtcNow };
        var img = new Image { Id = Guid.NewGuid(), Path = "/p.jpg", BlobName = "forbiddenblob", ReportId = report.Id };
        DbContext.Reports.Add(report);
        DbContext.Images.Add(img);
        await DbContext.SaveChangesAsync();

        var response = await HttpClient.DeleteAsync($"/api/Reports/{img.Id}/image");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteReport_Admin_ReturnsNoContent()
    {
        // create other user and report
        var otherUserId = Guid.NewGuid();
        var otherUser = new SP2026.Infrastructure.Entities.User { Id = otherUserId, Name = "OtherX", Email = $"other+{Guid.NewGuid():N}@cityfix.local", HashPassword = BCrypt.Net.BCrypt.HashPassword("p"), IsAdmin = false };
        DbContext.Users.Add(otherUser);

        var report = new Report { Id = Guid.NewGuid(), Title = "AdminDelete", Location = "L", Description = "D", Category = CategoryEnum.Parks, Status = StatusEnum.Submitted, UserId = otherUserId, CreatedAt = DateTime.UtcNow };
        DbContext.Reports.Add(report);
        await DbContext.SaveChangesAsync();

        // create admin user directly in DB
        var adminEmail = $"admin+{Guid.NewGuid():N}@cityfix.local";
        var admin = new SP2026.Infrastructure.Entities.User { Id = Guid.NewGuid(), Name = "AdminUser", Email = adminEmail, HashPassword = BCrypt.Net.BCrypt.HashPassword("AdminPass123!"), IsAdmin = true };
        DbContext.Users.Add(admin);
        await DbContext.SaveChangesAsync();

        // login as admin
        var adminClient = Factory.CreateClientWithCookies();
        var login = new { Email = adminEmail, Password = "AdminPass123!" };
        var loginResp = await adminClient.PostAsJsonAsync("/api/auth/login", login);
        loginResp.EnsureSuccessStatusCode();

        var response = await adminClient.DeleteAsync($"/api/Reports/{report.Id}");
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var persisted = await DbContext.Reports.AsNoTracking().SingleOrDefaultAsync(r => r.Id == report.Id);
        persisted.Should().BeNull();
    }

    [Fact]
    public async Task ChangeStatus_Admin_ReturnsNoContent_AndHistoryPersisted()
    {
        var report = new Report { Id = Guid.NewGuid(), Title = "StatusParent", Location = "L", Description = "D", Category = CategoryEnum.Signage, Status = StatusEnum.Submitted, UserId = Factory.TestUserId, CreatedAt = DateTime.UtcNow };
        DbContext.Reports.Add(report);
        await DbContext.SaveChangesAsync();

        // create admin user
        var adminEmail = $"admin2+{Guid.NewGuid():N}@cityfix.local";
        var admin = new SP2026.Infrastructure.Entities.User { Id = Guid.NewGuid(), Name = "AdminUser2", Email = adminEmail, HashPassword = BCrypt.Net.BCrypt.HashPassword("AdminPass123!"), IsAdmin = true };
        DbContext.Users.Add(admin);
        await DbContext.SaveChangesAsync();

        var adminClient = Factory.CreateClientWithCookies();
        var login = new { Email = adminEmail, Password = "AdminPass123!" };
        var loginResp = await adminClient.PostAsJsonAsync("/api/auth/login", login);
        loginResp.EnsureSuccessStatusCode();

        var resp = await adminClient.PostAsJsonAsync($"/api/Reports/{report.Id}/status", new { Status = "InProgress" });
        resp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var updated = await DbContext.Reports.AsNoTracking().SingleOrDefaultAsync(r => r.Id == report.Id);
        updated.Should().NotBeNull();
        updated!.Status.Should().Be(StatusEnum.InProgress);

        var hist = await DbContext.StatusHistories.AsNoTracking().SingleOrDefaultAsync(h => h.ReportId == report.Id && h.Status == StatusEnum.InProgress);
        hist.Should().NotBeNull();
    }

    [Fact]
    public async Task DeleteComment_Admin_ReturnsNoContent_AndRemoved()
    {
        var report = new Report { Id = Guid.NewGuid(), Title = "CParent", Location = "L", Description = "D", Category = CategoryEnum.Water, Status = StatusEnum.Submitted, UserId = Factory.TestUserId, CreatedAt = DateTime.UtcNow };
        var comment = new Comment { Id = Guid.NewGuid(), Content = "ToDelete", ReportId = report.Id, CreatedAt = DateTime.UtcNow };
        DbContext.Reports.Add(report);
        DbContext.Comments.Add(comment);
        await DbContext.SaveChangesAsync();

        var adminEmail = $"admin3+{Guid.NewGuid():N}@cityfix.local";
        var admin = new SP2026.Infrastructure.Entities.User { Id = Guid.NewGuid(), Name = "AdminUser3", Email = adminEmail, HashPassword = BCrypt.Net.BCrypt.HashPassword("AdminPass123!"), IsAdmin = true };
        DbContext.Users.Add(admin);
        await DbContext.SaveChangesAsync();

        var adminClient = Factory.CreateClientWithCookies();
        var login = new { Email = adminEmail, Password = "AdminPass123!" };
        var loginResp = await adminClient.PostAsJsonAsync("/api/auth/login", login);
        loginResp.EnsureSuccessStatusCode();

        var resp = await adminClient.DeleteAsync($"/api/Reports/{report.Id}/comments/{comment.Id}");
        resp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var persisted = await DbContext.Comments.AsNoTracking().SingleOrDefaultAsync(c => c.Id == comment.Id);
        persisted.Should().BeNull();
    }

    [Fact]
    public async Task DeleteImage_Owner_ReturnsNoContent_AndRemoved()
    {
        var report = new Report { Id = Guid.NewGuid(), Title = "ImgParent", Location = "L", Description = "D", Category = CategoryEnum.Sanitation, Status = StatusEnum.Submitted, UserId = Factory.TestUserId, CreatedAt = DateTime.UtcNow };
        var img = new Image { Id = Guid.NewGuid(), Path = "/p.jpg", BlobName = "todeleteblob", ReportId = report.Id };
        DbContext.Reports.Add(report);
        DbContext.Images.Add(img);
        await DbContext.SaveChangesAsync();

        var resp = await HttpClient.DeleteAsync($"/api/Reports/{img.Id}/image");
        resp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var persisted = await DbContext.Images.SingleOrDefaultAsync(i => i.Id == img.Id);
        persisted.Should().BeNull();
    }
}
