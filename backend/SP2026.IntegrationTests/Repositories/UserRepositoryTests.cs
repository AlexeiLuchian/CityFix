using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using SP2026.Infrastructure.Entities;
using SP2026.Infrastructure.Repositories;
using SP2026.IntegrationTests.Common;

namespace SP2026.IntegrationTests.Repositories;

public class UserRepositoryTests(IntegrationTestFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetUserAsync_ReturnsUser_WhenNameMatches()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = $"repo-user-{Guid.NewGuid():N}"[..20],
            Email = $"repo-user+{Guid.NewGuid():N}@cityfix.local",
            HashPassword = "hash",
            IsAdmin = false
        };

        DbContext.Users.Add(user);
        await DbContext.SaveChangesAsync();

        var repository = new UserRepository(DbContext);

        var result = await repository.GetUserAsync(user.Name);

        result.Should().NotBeNull();
        result!.Id.Should().Be(user.Id);
        result.Name.Should().Be(user.Name);
        result.Email.Should().Be(user.Email);
    }

    [Fact]
    public async Task GetUserAsync_ReturnsNull_WhenNameDoesNotMatch()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = $"repo-user-{Guid.NewGuid():N}"[..20],
            Email = $"repo-user+{Guid.NewGuid():N}@cityfix.local",
            HashPassword = "hash",
            IsAdmin = false
        };

        DbContext.Users.Add(user);
        await DbContext.SaveChangesAsync();

        var repository = new UserRepository(DbContext);

        var result = await repository.GetUserAsync("missing-user");

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsUser_WhenIdMatches()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = $"repo-user-{Guid.NewGuid():N}"[..20],
            Email = $"repo-user+{Guid.NewGuid():N}@cityfix.local",
            HashPassword = "hash",
            IsAdmin = true
        };

        DbContext.Users.Add(user);
        await DbContext.SaveChangesAsync();

        var repository = new UserRepository(DbContext);

        var result = await repository.GetByIdAsync(user.Id);

        result.Should().NotBeNull();
        result!.Id.Should().Be(user.Id);
        result.Name.Should().Be(user.Name);
        result.Email.Should().Be(user.Email);
        result.IsAdmin.Should().BeTrue();
    }
}