using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Mapster;
using Moq;
using SP2026.Business.Exceptions;
using SP2026.Business.Interfaces;
using SP2026.Business.Models;
using SP2026.Business.Services;
using SP2026.Infrastructure.Entities;
using SP2026.Infrastructure.Enums;
using SP2026.Infrastructure.Repositories.Interfaces;
using Shouldly;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace SP2026.UnitTests.ServicesTest
{
    public class ReportServiceTests
    {
        private readonly Mock<IRepository<Report>> _repositoryReportMock = new();
        private readonly Mock<IRepository<Comment>> _repositoryCommentMock = new();
        private readonly Mock<IRepository<Image>> _repositoryImageMock = new();
        private readonly Mock<IRepository<StatusHistory>> _repositoryStatusHistoryMock = new();
        private readonly Mock<IBlobRepository> _blobRepositoryMock = new();
        private readonly Mock<IRepository<User>> _repositoryUserMock = new();
        private readonly Mock<IEmailService> _emailServiceMock = new();
        private readonly ReportService _sut;
        private readonly List<Report> _allReports;

        public ReportServiceTests()
        {
            _sut = new ReportService(
                _repositoryReportMock.Object,
                _repositoryCommentMock.Object,
                _repositoryImageMock.Object,
                _repositoryStatusHistoryMock.Object,
                _blobRepositoryMock.Object,
                _repositoryUserMock.Object,
                _emailServiceMock.Object);

            // Create a master list of reports for testing filters
            _allReports = new List<Report>
            {
                new Report { Id = Guid.NewGuid(), Title = "Broken pothole on Main St", Description = "A large pothole", Category = CategoryEnum.Roads, Status = StatusEnum.Submitted, Location = "Copou", CreatedAt = DateTime.UtcNow.AddDays(-1), Comments = new List<Comment>() },
                new Report { Id = Guid.NewGuid(), Title = "Flickering street light", Description = "Light on Oak Ave is out", Category = CategoryEnum.Lighting, Status = StatusEnum.InProgress, Location = "Tatarasi", CreatedAt = DateTime.UtcNow.AddDays(-2), Comments = new List<Comment> { new Comment() } },
                new Report { Id = Guid.NewGuid(), Title = "Overflowing bin", Description = "The bin near the park is full", Category = CategoryEnum.Sanitation, Status = StatusEnum.Resolved, Location = "Copou", CreatedAt = DateTime.UtcNow.AddDays(-3), Comments = new List<Comment> { new Comment(), new Comment() } },
                new Report { Id = Guid.NewGuid(), Title = "Graffiti on park bench", Description = "Graffiti needs cleaning", Category = CategoryEnum.Parks, Status = StatusEnum.Submitted, Location = "Alexandru", CreatedAt = DateTime.UtcNow, Comments = new List<Comment>() }
            };

            // Setup the mock to use the real filtering logic on the master list
            _repositoryReportMock
                .Setup(r => r.FindAsync(It.IsAny<Expression<Func<Report, bool>>>(), It.IsAny<Expression<Func<Report, object>>[]>()))
                .ReturnsAsync((Expression<Func<Report, bool>> predicate, Expression<Func<Report, object>>[] includes) =>
                {
                    return _allReports.Where(predicate.Compile()).ToList();
                });
        }

        private static Report CreateValidReport(Guid? id = null, Guid? userId = null) => new()
        {
            Id = id ?? Guid.NewGuid(),
            UserId = userId ?? Guid.NewGuid(),
            Title = "Test Report",
            Description = "Test Description",
            Location = "Test Location",
            Category = CategoryEnum.Roads,
            Status = StatusEnum.Submitted,
            Images = new List<Image>(),
            Comments = new List<Comment>(),
            StatusHistories = new List<StatusHistory>()
        };

        private void SetupReportFound(Report report) =>
            _repositoryReportMock.Setup(r => r.GetByIdAsync(report.Id)).ReturnsAsync(report);

        private void SetupReportNotFound() =>
            _repositoryReportMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Report?)null);

        private void SetupCommentFound(Comment comment) =>
            _repositoryCommentMock.Setup(r => r.GetByIdAsync(comment.Id)).ReturnsAsync(comment);

        private void SetupCommentNotFound() =>
            _repositoryCommentMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Comment?)null);

        private void SetupImageFound(Image image) =>
            _repositoryImageMock.Setup(r => r.GetByIdAsync(image.Id)).ReturnsAsync(image);

        private Mock<IFormFile> CreateFileMock(string fileName)
        {
            var fileMock = new Mock<IFormFile>();
            fileMock.Setup(f => f.FileName).Returns(fileName);
            return fileMock;
        }

        private void SetupUploadedImage(Mock<IFormFile> fileMock, string returnedUrl, Action<string>? captureBlobName = null)
        {
            var setup = _blobRepositoryMock
                .Setup(b => b.UploadImageAsync(It.IsAny<string>(), fileMock.Object));

            if (captureBlobName is not null)
            {
                setup.Callback<string, IFormFile>((blobName, _) => captureBlobName(blobName));
            }

            setup.ReturnsAsync(returnedUrl);
        }

        // ===== GetAllAsync =====

        [Fact]
        public async Task GetAllAsync_When_NoFilters_Expect_ReturnsAllReports()
        {
            var result = await _sut.GetAllAsync(null, null, null, null, null, 1, 10);

            result.TotalCount.ShouldBe(_allReports.Count);
            result.Items.Count().ShouldBe(_allReports.Count);
        }

        [Fact]
        public async Task GetAllAsync_When_KeywordFilterApplied_Expect_ReturnOnlyMatchingReports()
        {
            var result = await _sut.GetAllAsync(null, null, null, "pothole", null, 1, 10);

            result.TotalCount.ShouldBe(1);
            result.Items.Single().Title.ShouldContain("pothole");
        }

        [Fact]
        public async Task GetAllAsync_When_CategoryFilterApplied_Expect_ReturnOnlyMatchingCategory()
        {
            var result = await _sut.GetAllAsync(CategoryEnum.Lighting, null, null, null, null, 1, 10);

            result.TotalCount.ShouldBe(1);
            result.Items.Single().Category.ShouldBe(CategoryEnum.Lighting);
        }

        [Fact]
        public async Task GetAllAsync_When_StatusFilterApplied_Expect_ReturnOnlyMatchingStatus()
        {
            var result = await _sut.GetAllAsync(null, StatusEnum.Resolved, null, null, null, 1, 10);

            result.TotalCount.ShouldBe(1);
            result.Items.Single().Status.ShouldBe(StatusEnum.Resolved);
        }

        [Fact]
        public async Task GetAllAsync_When_LocationFilterApplied_Expect_ReturnOnlyMatchingLocation()
        {
            var result = await _sut.GetAllAsync(null, null, "Copou", null, null, 1, 10);

            result.TotalCount.ShouldBe(2);
            result.Items.ShouldAllBe(r => r.Location == "Copou");
        }

        [Fact]
        public async Task GetAllAsync_When_SortByRelevance_Expect_OrderedByCommentsCountDescending()
        {
            var result = await _sut.GetAllAsync(null, null, null, null, "relevance", 1, 10);

            result.Items.First().Title.ShouldBe("Overflowing bin"); // 2 comments
            result.Items.ToList()[1].Title.ShouldBe("Flickering street light"); // 1 comment
        }

        [Fact]
        public async Task GetAllAsync_When_SortByDate_Expect_OrderedByDateDescending()
        {
            var result = await _sut.GetAllAsync(null, null, null, null, "date", 1, 10);

            result.Items.First().Title.ShouldBe("Graffiti on park bench"); // Most recent
            result.Items.ToList()[1].Title.ShouldBe("Broken pothole on Main St");
        }

        [Fact]
        public async Task GetAllAsync_With_Pagination_Expect_CorrectPageReturned()
        {
            var result = await _sut.GetAllAsync(null, null, null, null, "date", 2, 2);

            result.TotalCount.ShouldBe(4);
            result.Items.Count().ShouldBe(2);
            result.Items.First().Title.ShouldBe("Flickering street light"); // 3rd most recent
        }


        [Fact]
        public async Task GetAllAsync_When_NoReportsExist_Expect_ReturnEmptyPagedResultWithZeroTotalPages()
        {
            _repositoryReportMock
                .Setup(r => r.FindAsync(It.IsAny<Expression<Func<Report, bool>>>(), It.IsAny<Expression<Func<Report, object>>[]>()))
                .ReturnsAsync(new List<Report>());

            var result = await _sut.GetAllAsync(null, null, null, null, null, 1, 10);

            result.TotalCount.ShouldBe(0);
            result.Items.ShouldBeEmpty();
            result.TotalPages.ShouldBe(0);
        }

        [Fact]
        public async Task GetAllAsync_When_PageBeyondAvailableData_Expect_ReturnEmptyItemsButCorrectTotalCount()
        {
            var reports = new List<Report> { CreateValidReport(), CreateValidReport() };
            _repositoryReportMock
                .Setup(r => r.FindAsync(It.IsAny<Expression<Func<Report, bool>>>(), It.IsAny<Expression<Func<Report, object>>[]>()))
                .ReturnsAsync(reports);

            var result = await _sut.GetAllAsync(null, null, null, null, null, 5, 10);

            result.TotalCount.ShouldBe(2);
            result.Items.ShouldBeEmpty();
        }

        // ===== GetByIdAsync =====

        [Fact]
        public async Task GetByIdAsync_When_ReportExists_Expect_ReturnReportModel()
        {
            var report = CreateValidReport();
            SetupReportFound(report);
            _repositoryReportMock
                .Setup(r => r.FindAsync(It.IsAny<Expression<Func<Report, bool>>>(), It.IsAny<Expression<Func<Report, object>>[]>()))
                .ReturnsAsync(new[] { report });

            var result = await _sut.GetByIdAsync(report.Id);

            result.Id.ShouldBe(report.Id);
        }

        [Fact]
        public async Task GetByIdAsync_When_ReportNotFound_Expect_NotFoundException()
        {
            SetupReportNotFound();
            _repositoryReportMock
                .Setup(r => r.FindAsync(It.IsAny<Expression<Func<Report, bool>>>(), It.IsAny<Expression<Func<Report, object>>[]>()))
                .ReturnsAsync(Array.Empty<Report>());

            await Should.ThrowAsync<NotFoundException>(async () => await _sut.GetByIdAsync(Guid.NewGuid()));
        }

        [Fact]
        public async Task GetByIdAsync_When_ReportHasImages_Expect_MainImageUrlSetToFirstImagePath()
        {
            var report = CreateValidReport();
            report.Images.Add(new Image { Id = Guid.NewGuid(), ReportId = report.Id, Path = "https://blob/first.jpg", BlobName = "first.jpg" });
            report.Images.Add(new Image { Id = Guid.NewGuid(), ReportId = report.Id, Path = "https://blob/second.jpg", BlobName = "second.jpg" });
            SetupReportFound(report);

            _repositoryReportMock
                .Setup(r => r.FindAsync(It.IsAny<Expression<Func<Report, bool>>>(), It.IsAny<Expression<Func<Report, object>>[]>()))
                .ReturnsAsync(new[] { report });

            var result = await _sut.GetByIdAsync(report.Id);

            result.MainImageUrl.ShouldBe("https://blob/first.jpg");
        }

        // ===== CreateAsync =====

        [Fact]
        public async Task CreateAsync_When_ValidModel_Expect_AddAndSaveCalled_And_ReturnModel()
        {
            var model = CreateValidReport().Adapt<ReportModel>();

            var result = await _sut.CreateAsync(model);

            _repositoryReportMock.Verify(r => r.AddAsync(It.Is<Report>(rep =>
                rep.Status == StatusEnum.Submitted && rep.StatusHistories.Any())), Times.Once);
            _repositoryReportMock.Verify(r => r.SaveChangesAsync(), Times.Once);
            result.Id.ShouldNotBe(Guid.Empty);
            result.Status.ShouldBe(StatusEnum.Submitted);
        }

        // ===== GetCommentsAsync / GetImagesAsync / GetHistoryAsync =====

        [Fact]
        public async Task GetCommentsAsync_When_CommentsExist_Expect_ReturnOrderedComments()
        {
            var reportId = Guid.NewGuid();
            var c1 = new Comment { Content = "c1", CreatedAt = DateTime.UtcNow.AddDays(-1), ReportId = reportId };
            var c2 = new Comment { Content = "c2", CreatedAt = DateTime.UtcNow, ReportId = reportId };
            _repositoryCommentMock
                .Setup(r => r.FindAsync(It.IsAny<Expression<Func<Comment, bool>>>()))
                .ReturnsAsync(new[] { c2, c1 });

            var result = await _sut.GetCommentsAsync(reportId);

            result.First().Content.ShouldBe("c1");
        }

        [Fact]
        public async Task GetCommentsAsync_When_NoCommentsExist_Expect_ReturnEmptyCollection()
        {
            _repositoryCommentMock
                .Setup(r => r.FindAsync(It.IsAny<Expression<Func<Comment, bool>>>()))
                .ReturnsAsync(new List<Comment>());

            var result = await _sut.GetCommentsAsync(Guid.NewGuid());

            result.ShouldBeEmpty();
        }

        [Fact]
        public async Task GetImagesAsync_When_ImagesExist_Expect_ReturnImages()
        {
            var reportId = Guid.NewGuid();
            _repositoryImageMock
                .Setup(r => r.FindAsync(It.IsAny<Expression<Func<Image, bool>>>()))
                .ReturnsAsync(new[] { new Image { ReportId = reportId, Path = "p", BlobName = "b" } });

            var result = await _sut.GetImagesAsync(reportId);

            result.Count().ShouldBe(1);
        }

        [Fact]
        public async Task GetHistoryAsync_When_HistoryExists_Expect_ReturnOrderedHistory()
        {
            var reportId = Guid.NewGuid();
            var h1 = new StatusHistory { ReportId = reportId, ChangedAt = DateTime.UtcNow.AddDays(-1), Status = StatusEnum.InProgress };
            var h2 = new StatusHistory { ReportId = reportId, ChangedAt = DateTime.UtcNow, Status = StatusEnum.Submitted };
            _repositoryStatusHistoryMock
                .Setup(r => r.FindAsync(It.IsAny<Expression<Func<StatusHistory, bool>>>()))
                .ReturnsAsync(new[] { h2, h1 });

            var result = await _sut.GetHistoryAsync(reportId);

            result.First().ChangedAt.ShouldBe(h1.ChangedAt);
        }

        // ===== UpdateAsync =====

        [Fact]
        public async Task UpdateAsync_When_ReportNotFound_Expect_NotFoundException()
        {
            SetupReportNotFound();

            await Should.ThrowAsync<NotFoundException>(async () =>
                await _sut.UpdateAsync(Guid.NewGuid(), new ReportModel(), Guid.NewGuid(), false));
        }

        [Fact]
        public async Task UpdateAsync_When_NotOwnerAndNotAdmin_Expect_ForbiddenException()
        {
            var report = CreateValidReport();
            SetupReportFound(report);

            await Should.ThrowAsync<ForbiddenException>(async () =>
                await _sut.UpdateAsync(report.Id, new ReportModel(), Guid.NewGuid(), false));
        }

        [Fact]
        public async Task UpdateAsync_When_Owner_Expect_UpdateAndSaveCalled()
        {
            var report = CreateValidReport();
            var model = report.Adapt<ReportModel>();
            SetupReportFound(report);

            await _sut.UpdateAsync(report.Id, model, report.UserId, false);

            _repositoryReportMock.Verify(r => r.Update(It.IsAny<Report>()), Times.Once);
            _repositoryReportMock.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task UpdateAsync_When_NotOwnerButIsAdmin_Expect_UpdateAndSaveCalled()
        {
            var report = CreateValidReport();
            var model = report.Adapt<ReportModel>();
            SetupReportFound(report);

            await _sut.UpdateAsync(report.Id, model, Guid.NewGuid(), true);

            _repositoryReportMock.Verify(r => r.Update(It.IsAny<Report>()), Times.Once);
        }

        // ===== DeleteAsync =====

        [Fact]
        public async Task DeleteAsync_When_ReportNotFound_Expect_NotFoundException()
        {
            SetupReportNotFound();

            await Should.ThrowAsync<NotFoundException>(async () =>
                await _sut.DeleteAsync(Guid.NewGuid(), Guid.NewGuid(), false));
        }

        [Fact]
        public async Task DeleteAsync_When_NotOwnerAndNotAdmin_Expect_ForbiddenException()
        {
            var report = CreateValidReport();
            SetupReportFound(report);

            await Should.ThrowAsync<ForbiddenException>(async () =>
                await _sut.DeleteAsync(report.Id, Guid.NewGuid(), false));
        }

        [Fact]
        public async Task DeleteAsync_When_Owner_Expect_RemoveAndSaveCalled()
        {
            var report = CreateValidReport();
            SetupReportFound(report);

            await _sut.DeleteAsync(report.Id, report.UserId, false);

            _repositoryReportMock.Verify(r => r.Remove(It.IsAny<Report>()), Times.Once);
            _repositoryReportMock.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task DeleteAsync_When_NotOwnerButIsAdmin_Expect_RemoveAndSaveCalled()
        {
            var report = CreateValidReport();
            SetupReportFound(report);

            await _sut.DeleteAsync(report.Id, Guid.NewGuid(), true);

            _repositoryReportMock.Verify(r => r.Remove(It.IsAny<Report>()), Times.Once);
            _repositoryReportMock.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        // ===== AddCommentAsync / DuplicateAsync =====

        [Fact]
        public async Task AddCommentAsync_When_ReportNotFound_Expect_NotFoundException()
        {
            SetupReportNotFound();

            await Should.ThrowAsync<NotFoundException>(async () =>
                await _sut.AddCommentAsync(Guid.NewGuid(), new CommentModel()));
        }

        [Fact]
        public async Task AddCommentAsync_When_Valid_Expect_AddAndSaveCalled_And_ReturnModel()
        {
            var report = CreateValidReport();
            SetupReportFound(report);
            var model = new CommentModel { Content = "hello" };

            var result = await _sut.AddCommentAsync(report.Id, model);

            _repositoryCommentMock.Verify(r => r.AddAsync(It.Is<Comment>(c => c.Content == "hello")), Times.Once);
            result.Content.ShouldBe("hello");
        }

        [Fact]
        public async Task DuplicateAsync_When_ReportExists_Expect_AddCommentCalled()
        {
            var report = CreateValidReport();
            SetupReportFound(report);

            await _sut.DuplicateAsync(report.Id);

            _repositoryCommentMock.Verify(r => r.AddAsync(It.Is<Comment>(c => c.Content.Contains("+1"))), Times.Once);
        }

        // ===== ChangeStatusAsync =====

        [Fact]
        public async Task ChangeStatusAsync_When_ReportNotFound_Expect_NotFoundException()
        {
            SetupReportNotFound();

            await Should.ThrowAsync<NotFoundException>(async () =>
                await _sut.ChangeStatusAsync(Guid.NewGuid(), StatusEnum.InProgress));
        }

        [Fact]
        public async Task ChangeStatusAsync_When_Valid_Expect_UpdateAddHistoryAndSave()
        {
            var report = CreateValidReport();
            SetupReportFound(report);

            await _sut.ChangeStatusAsync(report.Id, StatusEnum.Resolved);

            _repositoryReportMock.Verify(r => r.Update(It.Is<Report>(rep => rep.Status == StatusEnum.Resolved)), Times.Once);
            _repositoryStatusHistoryMock.Verify(r => r.AddAsync(It.IsAny<StatusHistory>()), Times.Once);
        }

        // ===== DeleteCommentAsync =====

        [Fact]
        public async Task DeleteCommentAsync_When_CommentNotFound_Expect_NotFoundException()
        {
            SetupCommentNotFound();

            await Should.ThrowAsync<NotFoundException>(async () => await _sut.DeleteCommentAsync(Guid.NewGuid()));
        }

        [Fact]
        public async Task DeleteCommentAsync_When_CommentExists_Expect_RemoveAndSaveCalled()
        {
            var comment = new Comment { Id = Guid.NewGuid(), Content = "test", ReportId = Guid.NewGuid() };
            SetupCommentFound(comment);

            await _sut.DeleteCommentAsync(comment.Id);

            _repositoryCommentMock.Verify(r => r.Remove(It.IsAny<Comment>()), Times.Once);
        }

        // ===== DeleteImageAsync =====

        [Fact]
        public async Task DeleteImageAsync_When_ImageNotFound_Expect_NotFoundException()
        {
            _repositoryImageMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Image?)null);

            await Should.ThrowAsync<NotFoundException>(async () =>
                await _sut.DeleteImageAsync(Guid.NewGuid(), Guid.NewGuid(), false));
        }

        [Fact]
        public async Task DeleteImageAsync_When_NotOwnerAndNotAdmin_Expect_ForbiddenException()
        {
            var report = CreateValidReport();
            var image = new Image { Id = Guid.NewGuid(), ReportId = report.Id, Path = "p", BlobName = "b" };
            SetupImageFound(image);
            SetupReportFound(report);

            await Should.ThrowAsync<ForbiddenException>(async () =>
                await _sut.DeleteImageAsync(image.Id, Guid.NewGuid(), false));
        }

        [Fact]
        public async Task DeleteImageAsync_When_Owner_Expect_RemoveSaveAndBlobDeleteCalled()
        {
            var report = CreateValidReport();
            var image = new Image { Id = Guid.NewGuid(), ReportId = report.Id, Path = "p", BlobName = "blob123.jpg" };
            SetupImageFound(image);
            SetupReportFound(report);
            _blobRepositoryMock.Setup(b => b.DeleteImageAsync(image.BlobName)).ReturnsAsync(true);

            await _sut.DeleteImageAsync(image.Id, report.UserId, false);

            _repositoryImageMock.Verify(r => r.Remove(It.IsAny<Image>()), Times.Once);
            _blobRepositoryMock.Verify(b => b.DeleteImageAsync(image.BlobName), Times.Once);
        }

        [Fact]
        public async Task DeleteImageAsync_When_NotOwnerButIsAdmin_Expect_RemoveAndSaveCalled()
        {
            var report = CreateValidReport();
            var image = new Image { Id = Guid.NewGuid(), ReportId = report.Id, Path = "p", BlobName = "blob123.jpg" };
            SetupImageFound(image);
            SetupReportFound(report);
            _blobRepositoryMock.Setup(b => b.DeleteImageAsync(image.BlobName)).ReturnsAsync(true);

            await _sut.DeleteImageAsync(image.Id, Guid.NewGuid(), true);

            _repositoryImageMock.Verify(r => r.Remove(It.IsAny<Image>()), Times.Once);
        }

        // ===== UploadImageAsync =====

        [Fact]
        public async Task UploadImageAsync_When_ReportNotFound_Expect_NotFoundException()
        {
            _repositoryReportMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Report?)null);
            var fileMock = new Mock<IFormFile>();

            await Should.ThrowAsync<NotFoundException>(async () =>
                await _sut.UploadImageAsync(Guid.NewGuid(), fileMock.Object, Guid.NewGuid(), false));
        }

        [Fact]
        public async Task UploadImageAsync_When_NotOwnerAndNotAdmin_Expect_UploadSucceeds()
        {
            var report = CreateValidReport();
            _repositoryReportMock.Setup(r => r.GetByIdAsync(report.Id)).ReturnsAsync(report);

            var fileMock = new Mock<IFormFile>();
            fileMock.Setup(f => f.FileName).Returns("photo.jpg");
            _blobRepositoryMock
                .Setup(b => b.UploadImageAsync(It.IsAny<string>(), fileMock.Object))
                .ReturnsAsync("https://blob/photo.jpg");

            var result = await _sut.UploadImageAsync(report.Id, fileMock.Object, Guid.NewGuid(), false);

            result.ShouldNotBeNull();
            _repositoryImageMock.Verify(r => r.AddAsync(It.IsAny<Image>()), Times.Once);
        }

        [Fact]
        public async Task UploadImageAsync_When_Owner_Expect_UploadAddSaveCalled_And_ReturnImageModel()
        {
            var report = CreateValidReport();
            _repositoryReportMock.Setup(r => r.GetByIdAsync(report.Id)).ReturnsAsync(report);

            var fileMock = new Mock<IFormFile>();
            fileMock.Setup(f => f.FileName).Returns("photo.jpg");
            _blobRepositoryMock
                .Setup(b => b.UploadImageAsync(It.IsAny<string>(), fileMock.Object))
                .ReturnsAsync("https://blob/photo.jpg");

            var result = await _sut.UploadImageAsync(report.Id, fileMock.Object, report.UserId, false);

            _repositoryImageMock.Verify(r => r.AddAsync(It.IsAny<Image>()), Times.Once);
            result.Path.ShouldBe("https://blob/photo.jpg");
        }

        [Fact]
        public async Task UploadImageAsync_When_NotOwnerButIsAdmin_Expect_UploadSucceeds()
        {
            var report = CreateValidReport();
            _repositoryReportMock.Setup(r => r.GetByIdAsync(report.Id)).ReturnsAsync(report);

            var fileMock = new Mock<IFormFile>();
            fileMock.Setup(f => f.FileName).Returns("photo.jpg");
            _blobRepositoryMock
                .Setup(b => b.UploadImageAsync(It.IsAny<string>(), fileMock.Object))
                .ReturnsAsync("https://blob/photo.jpg");

            var result = await _sut.UploadImageAsync(report.Id, fileMock.Object, Guid.NewGuid(), true);

            result.ShouldNotBeNull();
            _repositoryImageMock.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task UploadImageAsync_When_FileHasNoExtension_Expect_BlobNameWithoutExtension()
        {
            var report = CreateValidReport();
            _repositoryReportMock.Setup(r => r.GetByIdAsync(report.Id)).ReturnsAsync(report);

            var fileMock = new Mock<IFormFile>();
            fileMock.Setup(f => f.FileName).Returns("photo");

            string? capturedBlobName = null;
            _blobRepositoryMock
                .Setup(b => b.UploadImageAsync(It.IsAny<string>(), fileMock.Object))
                .Callback<string, IFormFile>((blobName, _) => capturedBlobName = blobName)
                .ReturnsAsync("https://blob/photo");

            await _sut.UploadImageAsync(report.Id, fileMock.Object, report.UserId, false);

            capturedBlobName.ShouldNotBeNull();
            capturedBlobName.ShouldNotContain(".");
        }

    }
}
