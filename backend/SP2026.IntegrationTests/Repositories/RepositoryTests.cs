using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using SP2026.Infrastructure.Entities;
using SP2026.Infrastructure.Enums;
using SP2026.Infrastructure.Repositories;
using SP2026.IntegrationTests.Common;

namespace SP2026.IntegrationTests.Repositories;

public class RepositoryTests(IntegrationTestFactory factory) : BaseIntegrationTest(factory)
{
    private async Task<User> GetSeedUserAsync()
    {
        return await DbContext.Users.SingleAsync(u => u.Email == AuthHelper.TestEmail);
    }

    private static Report CreateReport(User user, string suffix)
    {
        return new Report
        {
            Id = Guid.NewGuid(),
            Title = $"repo-report-{suffix}",
            Location = $"Repository Test Location {suffix}",
            Description = $"Repository test description {suffix}",
            Status = StatusEnum.Submitted,
            Category = CategoryEnum.Roads,
            CreatedAt = DateTime.UtcNow,
            UserId = user.Id,
            User = user
        };
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsPersistedReport_WhenIdMatches()
    {
        var user = await GetSeedUserAsync();
        var report = CreateReport(user, Guid.NewGuid().ToString("N")[..12]);

        DbContext.Reports.Add(report);
        await DbContext.SaveChangesAsync();

        var repository = new Repository<Report>(DbContext);

        var result = await repository.GetByIdAsync(report.Id);

        result.Should().NotBeNull();
        result!.Id.Should().Be(report.Id);
        result.Title.Should().Be(report.Title);
        result.UserId.Should().Be(user.Id);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsInsertedReports()
    {
        var user = await GetSeedUserAsync();
        var report1 = CreateReport(user, Guid.NewGuid().ToString("N")[..12]);
        var report2 = CreateReport(user, Guid.NewGuid().ToString("N")[..12]);

        DbContext.Reports.AddRange(report1, report2);
        await DbContext.SaveChangesAsync();

        var repository = new Repository<Report>(DbContext);

        var results = await repository.GetAllAsync();

        results.Should().Contain(r => r.Id == report1.Id && r.Title == report1.Title);
        results.Should().Contain(r => r.Id == report2.Id && r.Title == report2.Title);
    }

    [Fact]
    public async Task FindAsync_WithIncludes_ReturnsReportWithLoadedNavigationProperties()
    {
        var user = await GetSeedUserAsync();
        var report = CreateReport(user, Guid.NewGuid().ToString("N")[..12]);
        report.Comments.Add(new Comment
        {
            Content = $"Comment {Guid.NewGuid():N}"[..20],
            CreatedAt = DateTime.UtcNow
        });

        DbContext.Reports.Add(report);
        await DbContext.SaveChangesAsync();

        var repository = new Repository<Report>(DbContext);

        var results = await repository.FindAsync(
            r => r.Id == report.Id,
            r => r.User,
            r => r.Comments);

        results.Should().ContainSingle();
        var loaded = results.Single();
        loaded.User.Should().NotBeNull();
        loaded.User.Email.Should().Be(user.Email);
        loaded.Comments.Should().ContainSingle(c => c.Content == report.Comments.Single().Content);
    }

    [Fact]
    public async Task Query_ReturnsQueryableThatCanBeFurtherFiltered()
    {
        var user = await GetSeedUserAsync();
        var report = CreateReport(user, Guid.NewGuid().ToString("N")[..12]);

        DbContext.Reports.Add(report);
        await DbContext.SaveChangesAsync();

        var repository = new Repository<Report>(DbContext);

        var results = await repository.Query()
            .Where(r => r.Id == report.Id)
            .ToListAsync();

        results.Should().ContainSingle(r => r.Id == report.Id);
    }

    [Fact]
    public async Task AddAsync_And_SaveChangesAsync_PersistsNewReport()
    {
        var user = await GetSeedUserAsync();
        var report = CreateReport(user, Guid.NewGuid().ToString("N")[..12]);
        var repository = new Repository<Report>(DbContext);

        await repository.AddAsync(report);
        await repository.SaveChangesAsync();

        var persisted = await DbContext.Reports.AsNoTracking().SingleAsync(r => r.Id == report.Id);

        persisted.Title.Should().Be(report.Title);
        persisted.Location.Should().Be(report.Location);
        persisted.UserId.Should().Be(user.Id);
    }

    [Fact]
    public async Task Update_And_SaveChangesAsync_PersistsChanges()
    {
        var user = await GetSeedUserAsync();
        var report = CreateReport(user, Guid.NewGuid().ToString("N")[..12]);
        DbContext.Reports.Add(report);
        await DbContext.SaveChangesAsync();

        var repository = new Repository<Report>(DbContext);

        report.Title = $"updated-{Guid.NewGuid():N}"[..20];
        repository.Update(report);
        await repository.SaveChangesAsync();

        var persisted = await DbContext.Reports.AsNoTracking().SingleAsync(r => r.Id == report.Id);

        persisted.Title.Should().Be(report.Title);
    }

    [Fact]
    public async Task Remove_And_SaveChangesAsync_DeletesEntityFromDatabase()
    {
        var user = await GetSeedUserAsync();
        var report = CreateReport(user, Guid.NewGuid().ToString("N")[..12]);
        DbContext.Reports.Add(report);
        await DbContext.SaveChangesAsync();

        var repository = new Repository<Report>(DbContext);

        repository.Remove(report);
        await repository.SaveChangesAsync();

        var persisted = await DbContext.Reports.AsNoTracking().SingleOrDefaultAsync(r => r.Id == report.Id);

        persisted.Should().BeNull();
    }
}