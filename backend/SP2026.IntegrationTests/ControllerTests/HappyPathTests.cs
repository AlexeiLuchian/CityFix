using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using SP2026.Business.Models;
using SP2026.Infrastructure.Entities;
using SP2026.Infrastructure.Enums;
using SP2026.IntegrationTests.Common;
using Xunit;

namespace SP2026.IntegrationTests.ControllerTests;

public class HappyPathTests(IntegrationTestFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly JsonSerializerOptions ReportJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task Full_HappyPath_Register_Login_CreateReport_AddComment_AddImage_GetImage_Logout()
    {
        // use a fresh client that will store cookies for the session
        var client = Factory.CreateClientWithCookies();

        // 1. Register unique user
        var email = $"hp+{Guid.NewGuid():N}@cityfix.local";
        var register = new { Name = "happy" + Guid.NewGuid().ToString("N").Substring(0, 8), Email = email, Password = "Passw0rd!123" };
        var rResp = await client.PostAsJsonAsync("/api/auth/register", register);
        rResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 2. Login
        var login = new { Email = email, Password = "Passw0rd!123" };
        var lResp = await client.PostAsJsonAsync("/api/auth/login", login);
        lResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // verify cookies set
        lResp.Headers.TryGetValues("Set-Cookie", out var sc).Should().BeTrue();
        sc!.Any(s => s.StartsWith("X-Access-Token=", StringComparison.OrdinalIgnoreCase)).Should().BeTrue();
        sc!.Any(s => s.StartsWith("X-Refresh-Token=", StringComparison.OrdinalIgnoreCase)).Should().BeTrue();

        var loginBody = await lResp.Content.ReadFromJsonAsync<JsonElement>();
        loginBody.GetProperty("userName").GetString().Should().NotBeNullOrWhiteSpace();
        var loginUserId = Guid.Parse(loginBody.GetProperty("userId").GetString()!);
        loginUserId.Should().NotBeEmpty();

        // 3. Create a report
        var model = new
        {
            Title = "HappyPath Issue",
            Location = "Unit Test Ave",
            Description = "Full happy path repro",
            Category = "Signage",
            Status = "Submitted",
            CreatedAt = System.DateTime.UtcNow
        };

        var createResp = await client.PostAsJsonAsync("/api/Reports", model);
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);

        var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        created.GetProperty("title").GetString().Should().Be(model.Title);
        created.GetProperty("location").GetString().Should().Be(model.Location);
        created.GetProperty("description").GetString().Should().Be(model.Description);
        created.GetProperty("status").GetString().Should().Be("Submitted");
        created.GetProperty("category").GetString().Should().Be("Signage");
        created.GetProperty("commentsCount").GetInt32().Should().Be(0);
        created.GetProperty("mainImageUrl").ValueKind.Should().Be(JsonValueKind.Null);

        var reportId = Guid.Parse(created.GetProperty("id").GetString()!);

        // persisted check
        var persisted = await DbContext.Reports.AsNoTracking().SingleOrDefaultAsync(r => r.Id == reportId);
        persisted.Should().NotBeNull();
        persisted!.Title.Should().Be(model.Title);
        persisted.Status.Should().Be(StatusEnum.Submitted);
        persisted.UserId.Should().Be(loginUserId);

        // 4. Add a comment
        var commentModel = new { Content = "This is a comment from happy path" };
        var commentResp = await client.PostAsJsonAsync($"/api/Reports/{reportId}/comments", commentModel);
        commentResp.StatusCode.Should().Be(HttpStatusCode.Created);

        var commentCreated = await commentResp.Content.ReadFromJsonAsync<JsonElement>();
        commentCreated.GetProperty("content").GetString().Should().Be(commentModel.Content);
        commentCreated.GetProperty("reportId").GetGuid().Should().Be(reportId);

        var commentsGet = await client.GetAsync($"/api/Reports/{reportId}/comments");
        commentsGet.StatusCode.Should().Be(HttpStatusCode.OK);
        var comments = await commentsGet.Content.ReadFromJsonAsync<List<JsonElement>>();
        comments.Should().NotBeNull();
        comments!.Should().ContainSingle(c => c.GetProperty("content").GetString() == commentModel.Content);

        // verify persisted comment
        var persistedComment = await DbContext.Comments.AsNoTracking().SingleOrDefaultAsync(c => c.ReportId == reportId && c.Content == commentModel.Content);
        persistedComment.Should().NotBeNull();

        // 5. Upload an image
        var bytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xDB, 0xFF, 0xD9 };
        using var content = new MultipartFormDataContent();
        var byteContent = new ByteArrayContent(bytes);
        byteContent.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        content.Add(byteContent, "file", "hp.jpg");

        var imgResp = await client.PostAsync($"/api/Reports/{reportId}/image", content);
        imgResp.StatusCode.Should().Be(HttpStatusCode.Created);

        var createdImage = await imgResp.Content.ReadFromJsonAsync<JsonElement>();
        createdImage.GetProperty("reportId").GetGuid().Should().Be(reportId);
        createdImage.GetProperty("path").GetString().Should().StartWith("/images/");
        var blobName = createdImage.GetProperty("blobName").GetString();
        blobName.Should().NotBeNullOrWhiteSpace();

        // verify image persisted in DB
        var persistedImage = await DbContext.Images.AsNoTracking().SingleOrDefaultAsync(i => i.ReportId == reportId);
        persistedImage.Should().NotBeNull();
        persistedImage!.BlobName.Should().Be(blobName);

        // 6. Get images for report
        var imagesResp = await client.GetAsync($"/api/Reports/{reportId}/images");
        imagesResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var images = await imagesResp.Content.ReadFromJsonAsync<List<JsonElement>>();
        images.Should().NotBeNull();
        images!.Should().ContainSingle(i => i.GetProperty("blobName").GetString() == blobName);

        var fileResp = await client.GetAsync($"/api/images/{blobName}");
        fileResp.StatusCode.Should().Be(HttpStatusCode.OK);
        fileResp.Content.Headers.ContentType!.MediaType.Should().Be("image/jpeg");
        (await fileResp.Content.ReadAsByteArrayAsync()).Should().Equal(bytes);

        // 7. Logout
        var logoutResp = await client.PostAsJsonAsync("/api/auth/logout", new { });
        logoutResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // subsequent protected endpoint should be unauthorized
        var afterLogout = await client.GetAsync("/api/Reports?page=1&pageSize=1");
        afterLogout.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Full_HappyPath_Register_Login_CreateReport_DeleteComment_DeleteImage_DeleteReport_Logout()
    {
        var client = Factory.CreateClientWithCookies();

        var email = $"hp-cleanup+{Guid.NewGuid():N}@cityfix.local";
        var password = "Passw0rd!123";

        var register = new { Name = "cleanup" + Guid.NewGuid().ToString("N")[..8], Email = email, Password = password };
        (await client.PostAsJsonAsync("/api/auth/register", register)).StatusCode.Should().Be(HttpStatusCode.OK);

        (await client.PostAsJsonAsync("/api/auth/login", new { Email = email, Password = password })).StatusCode.Should().Be(HttpStatusCode.OK);

        var createResp = await client.PostAsJsonAsync("/api/Reports", new
        {
            Title = "HappyPath Cleanup Issue",
            Location = "Cleanup Ave",
            Description = "End-to-end cleanup flow",
            Category = "Roads",
            Status = "Submitted",
            CreatedAt = System.DateTime.UtcNow
        });
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);

        var created = await createResp.Content.ReadFromJsonAsync<ReportModel>(ReportJsonOptions);
        created.Should().NotBeNull();

        var reportId = created.Id ?? throw new InvalidOperationException("Report id was missing.");

        var commentResp = await client.PostAsJsonAsync($"/api/Reports/{reportId}/comments", new { Content = "Cleanup comment" });
        commentResp.StatusCode.Should().Be(HttpStatusCode.Created);

        var comment = await commentResp.Content.ReadFromJsonAsync<CommentModel>();
        comment.Should().NotBeNull();
        comment!.ReportId.Should().Be(reportId);

        using var content = new MultipartFormDataContent();
        var byteContent = new ByteArrayContent(new byte[] { 0xFF, 0xD8, 0xFF, 0xDB, 0xFF, 0xD9 });
        byteContent.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        content.Add(byteContent, "file", "cleanup.jpg");

        var imageResp = await client.PostAsync($"/api/Reports/{reportId}/image", content);
        imageResp.StatusCode.Should().Be(HttpStatusCode.Created);

        var image = await imageResp.Content.ReadFromJsonAsync<ImageModel>();
        image.Should().NotBeNull();
        image!.ReportId.Should().Be(reportId);

        var reportResp = await client.GetAsync($"/api/Reports/{reportId}");
        reportResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var report = await reportResp.Content.ReadFromJsonAsync<ReportModel>(ReportJsonOptions);
        report.Should().NotBeNull();
        report!.CommentsCount.Should().Be(1);
        report.MainImageUrl.Should().Be(image.Path);

        var adminClient = await CreateLoggedInAdminClientAsync("admin-cleanup");

        var deleteCommentResp = await adminClient.DeleteAsync($"/api/Reports/{reportId}/comments/{comment.Id}");
        deleteCommentResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var deleteImageResp = await adminClient.DeleteAsync($"/api/Reports/{image.Id}/image");
        deleteImageResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var deleteReportResp = await adminClient.DeleteAsync($"/api/Reports/{reportId}");
        deleteReportResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await DbContext.Reports.AsNoTracking().SingleOrDefaultAsync(r => r.Id == reportId)).Should().BeNull();
        (await DbContext.Comments.AsNoTracking().SingleOrDefaultAsync(c => c.Id == comment.Id)).Should().BeNull();
        (await DbContext.Images.AsNoTracking().SingleOrDefaultAsync(i => i.Id == image.Id)).Should().BeNull();

        var logoutResp = await adminClient.PostAsJsonAsync("/api/auth/logout", new { });
        logoutResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var afterLogout = await adminClient.GetAsync("/api/Reports?page=1&pageSize=1");
        afterLogout.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Full_HappyPath_Register_Login_CreateReport_UpdateReport_AddComment_AddImage_GetHistory_Duplicate_Logout()
    {
        var client = Factory.CreateClientWithCookies();

        var email = $"hp-big+{Guid.NewGuid():N}@cityfix.local";
        var password = "Passw0rd!123";
        var name = "big" + Guid.NewGuid().ToString("N")[..8];

        (await client.PostAsJsonAsync("/api/auth/register", new { Name = name, Email = email, Password = password })).StatusCode.Should().Be(HttpStatusCode.OK);
        var loginResp = await client.PostAsJsonAsync("/api/auth/login", new { Email = email, Password = password });
        loginResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var loginBody = await loginResp.Content.ReadFromJsonAsync<JsonElement>();
        loginBody.GetProperty("userName").GetString().Should().NotBeNullOrWhiteSpace();
        var userId = Guid.Parse(loginBody.GetProperty("userId").GetString()!);
        userId.Should().NotBeEmpty();

        var createModel = new
        {
            Title = "Big Happy Path Issue",
            Location = "Big Test Blvd",
            Description = "Start of the larger happy path",
            Category = "Lighting",
            Status = "Submitted",
            CreatedAt = System.DateTime.UtcNow
        };

        var createResp = await client.PostAsJsonAsync("/api/Reports", createModel);
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);

        var created = await createResp.Content.ReadFromJsonAsync<ReportModel>(ReportJsonOptions);
        created.Should().NotBeNull();
        created.Title.Should().Be(createModel.Title);
        created.Location.Should().Be(createModel.Location);
        created.Description.Should().Be(createModel.Description);
        created.Category.Should().Be(CategoryEnum.Lighting);
        created.Status.Should().Be(StatusEnum.Submitted);

        var reportId = created.Id ?? throw new InvalidOperationException("Report id was missing.");

        var updateModel = new
        {
            Title = "Big Happy Path Issue - Updated",
            Location = "Big Test Blvd 2",
            Description = "Updated description",
            Category = "Water",
            Status = "Submitted",
            CreatedAt = created.CreatedAt
        };

        using var updateRequest = new HttpRequestMessage(HttpMethod.Put, $"/api/Reports/{reportId}")
        {
            Content = JsonContent.Create(updateModel)
        };
        var updateResp = await client.SendAsync(updateRequest);
        updateResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var commentResp = await client.PostAsJsonAsync($"/api/Reports/{reportId}/comments", new { Content = "Big happy path comment" });
        commentResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var comment = await commentResp.Content.ReadFromJsonAsync<CommentModel>();
        comment.Should().NotBeNull();

        using var uploadContent = new MultipartFormDataContent();
        var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xDB, 0xFF, 0xD9 };
        var uploadBytes = new ByteArrayContent(imageBytes);
        uploadBytes.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        uploadContent.Add(uploadBytes, "file", "big.jpg");

        var imageResp = await client.PostAsync($"/api/Reports/{reportId}/image", uploadContent);
        imageResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var image = await imageResp.Content.ReadFromJsonAsync<ImageModel>();
        image.Should().NotBeNull();

        var getReportResp = await client.GetAsync($"/api/Reports/{reportId}");
        getReportResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var report = await getReportResp.Content.ReadFromJsonAsync<ReportModel>(ReportJsonOptions);
        report.Should().NotBeNull();
        report!.Title.Should().Be(updateModel.Title);
        report.Location.Should().Be(updateModel.Location);
        report.Description.Should().Be(updateModel.Description);
        report.Category.Should().Be(CategoryEnum.Water);
        report.Status.Should().Be(StatusEnum.Submitted);
        report.CommentsCount.Should().Be(1);
        report.MainImageUrl.Should().Be(image!.Path);

        var historyResp = await client.GetAsync($"/api/Reports/{reportId}/history");
        historyResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var history = await historyResp.Content.ReadFromJsonAsync<List<StatusHistoryModel>>(ReportJsonOptions);
        history.Should().NotBeNull();
        history!.Should().ContainSingle();
        history[0].Status.Should().Be(StatusEnum.Submitted);
        history[0].ReportId.Should().Be(reportId);

        var duplicateResp = await client.PostAsync($"/api/Reports/{reportId}/duplicate", null);
        duplicateResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var commentsResp = await client.GetAsync($"/api/Reports/{reportId}/comments");
        commentsResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var comments = await commentsResp.Content.ReadFromJsonAsync<List<CommentModel>>();
        comments.Should().NotBeNull();
        comments!.Should().Contain(c => c.Content == "Big happy path comment");
        comments.Should().Contain(c => c.Content == "+1 (am si eu problema asta)");
        comments.Count.Should().Be(2);

        var reportAfterDuplicateResp = await client.GetAsync($"/api/Reports/{reportId}");
        reportAfterDuplicateResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var reportAfterDuplicate = await reportAfterDuplicateResp.Content.ReadFromJsonAsync<ReportModel>(ReportJsonOptions);
        reportAfterDuplicate.Should().NotBeNull();
        reportAfterDuplicate!.CommentsCount.Should().Be(2);
        reportAfterDuplicate.MainImageUrl.Should().Be(image.Path);

        var logoutResp = await client.PostAsJsonAsync("/api/auth/logout", new { });
        logoutResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var afterLogout = await client.GetAsync("/api/Reports?page=1&pageSize=1");
        afterLogout.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Full_HappyPath_Admin_ChangeStatus_DeleteReport_Logout()
    {
        var ownerClient = Factory.CreateClientWithCookies();

        var ownerEmail = $"hp-owner+{Guid.NewGuid():N}@cityfix.local";
        var ownerPassword = "Passw0rd!123";
        var ownerName = "owner" + Guid.NewGuid().ToString("N")[..8];

        (await ownerClient.PostAsJsonAsync("/api/auth/register", new { Name = ownerName, Email = ownerEmail, Password = ownerPassword })).StatusCode.Should().Be(HttpStatusCode.OK);
        (await ownerClient.PostAsJsonAsync("/api/auth/login", new { Email = ownerEmail, Password = ownerPassword })).StatusCode.Should().Be(HttpStatusCode.OK);

        var createResp = await ownerClient.PostAsJsonAsync("/api/Reports", new
        {
            Title = "Admin Flow Report",
            Location = "Admin Street",
            Description = "Needs moderation",
            Category = "Roads",
            Status = "Submitted",
            CreatedAt = System.DateTime.UtcNow
        });
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);

        var created = await createResp.Content.ReadFromJsonAsync<ReportModel>(ReportJsonOptions);
        created.Should().NotBeNull();
        var reportId = created.Id ?? throw new InvalidOperationException("Report id was missing.");

        var commentResp = await ownerClient.PostAsJsonAsync($"/api/Reports/{reportId}/comments", new { Content = "Admin flow comment" });
        commentResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var comment = await commentResp.Content.ReadFromJsonAsync<CommentModel>();
        comment.Should().NotBeNull();

        var adminClient = await CreateLoggedInAdminClientAsync("admin-status");

        (await adminClient.PostAsJsonAsync($"/api/Reports/{reportId}/status", new { Status = "InProgress" })).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var deleteCommentResp = await adminClient.DeleteAsync($"/api/Reports/{reportId}/comments/{comment!.Id}");
        deleteCommentResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await adminClient.PostAsJsonAsync($"/api/Reports/{reportId}/status", new { Status = "Resolved" })).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var historyResp = await ownerClient.GetAsync($"/api/Reports/{reportId}/history");
        historyResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var history = await historyResp.Content.ReadFromJsonAsync<List<StatusHistoryModel>>(ReportJsonOptions);
        history.Should().NotBeNull();
        history!.Should().HaveCount(3);
        history.Select(h => h.Status).Should().Equal(StatusEnum.Submitted, StatusEnum.InProgress, StatusEnum.Resolved);

        var commentsResp = await ownerClient.GetAsync($"/api/Reports/{reportId}/comments");
        commentsResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var comments = await commentsResp.Content.ReadFromJsonAsync<List<CommentModel>>();
        comments.Should().NotBeNull();
        comments!.Should().BeEmpty();

        var deleteResp = await adminClient.DeleteAsync($"/api/Reports/{reportId}");
        deleteResp.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await DbContext.Reports.AsNoTracking().SingleOrDefaultAsync(r => r.Id == reportId)).Should().BeNull();

        var logoutResp = await adminClient.PostAsJsonAsync("/api/auth/logout", new { });
        logoutResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var afterLogout = await adminClient.GetAsync("/api/Reports?page=1&pageSize=1");
        afterLogout.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Full_HappyPath_Register_Login_CreateReport_GetReport_UpdateReport_GetReport_DeleteReport_Logout()
    {
        var client = Factory.CreateClientWithCookies();

        var email = $"hp-lifecycle+{Guid.NewGuid():N}@cityfix.local";
        var password = "Passw0rd!123";
        var name = "life" + Guid.NewGuid().ToString("N")[..8];

        (await client.PostAsJsonAsync("/api/auth/register", new { Name = name, Email = email, Password = password })).StatusCode.Should().Be(HttpStatusCode.OK);

        var loginResp = await client.PostAsJsonAsync("/api/auth/login", new { Email = email, Password = password });
        loginResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var createResp = await client.PostAsJsonAsync("/api/Reports", new
        {
            Title = "Lifecycle Report",
            Location = "Lifecycle Street",
            Description = "Initial lifecycle description",
            Category = "Parks",
            Status = "Submitted",
            CreatedAt = System.DateTime.UtcNow
        });
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);

        var created = await createResp.Content.ReadFromJsonAsync<ReportModel>(ReportJsonOptions);
        created.Should().NotBeNull();
        var reportId = created.Id ?? throw new InvalidOperationException("Report id was missing.");

        var getResp = await client.GetAsync($"/api/Reports/{reportId}");
        getResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var report = await getResp.Content.ReadFromJsonAsync<ReportModel>(ReportJsonOptions);
        report.Should().NotBeNull();
        report!.Title.Should().Be("Lifecycle Report");
        report.Location.Should().Be("Lifecycle Street");
        report.Description.Should().Be("Initial lifecycle description");
        report.Category.Should().Be(CategoryEnum.Parks);
        report.CommentsCount.Should().Be(0);

        using var updateRequest = new HttpRequestMessage(HttpMethod.Put, $"/api/Reports/{reportId}")
        {
            Content = JsonContent.Create(new
            {
                Title = "Lifecycle Report - Updated",
                Location = "Lifecycle Street 2",
                Description = "Updated lifecycle description",
                Category = "Water",
                Status = "Submitted",
                CreatedAt = report.CreatedAt
            })
        };

        var updateResp = await client.SendAsync(updateRequest);
        updateResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var updatedResp = await client.GetAsync($"/api/Reports/{reportId}");
        updatedResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await updatedResp.Content.ReadFromJsonAsync<ReportModel>(ReportJsonOptions);
        updated.Should().NotBeNull();
        updated!.Title.Should().Be("Lifecycle Report - Updated");
        updated.Location.Should().Be("Lifecycle Street 2");
        updated.Description.Should().Be("Updated lifecycle description");
        updated.Category.Should().Be(CategoryEnum.Water);

        var deleteResp = await client.DeleteAsync($"/api/Reports/{reportId}");
        deleteResp.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await DbContext.Reports.AsNoTracking().SingleOrDefaultAsync(r => r.Id == reportId)).Should().BeNull();

        var logoutResp = await client.PostAsJsonAsync("/api/auth/logout", new { });
        logoutResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var afterLogout = await client.GetAsync("/api/Reports?page=1&pageSize=1");
        afterLogout.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<SP2026.IntegrationTests.Common.CookieHandlingHttpClient> CreateLoggedInAdminClientAsync(string prefix)
    {
        var adminEmail = $"{prefix}+{Guid.NewGuid():N}@cityfix.local";
        var adminPassword = "AdminPass123!";

        DbContext.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            Name = "AdminUser",
            Email = adminEmail,
            HashPassword = BCrypt.Net.BCrypt.HashPassword(adminPassword),
            IsAdmin = true
        });
        await DbContext.SaveChangesAsync();

        var adminClient = Factory.CreateClientWithCookies();
        var loginResp = await adminClient.PostAsJsonAsync("/api/auth/login", new { Email = adminEmail, Password = adminPassword });
        loginResp.StatusCode.Should().Be(HttpStatusCode.OK);

        return adminClient;
    }
}

