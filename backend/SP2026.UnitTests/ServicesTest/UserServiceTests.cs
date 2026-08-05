using Shouldly;
using SP2026.Business.Exceptions;
using SP2026.Business.Models;
using SP2026.Business.Services;
using SP2026.Infrastructure.Entities;
using SP2026.Infrastructure.Repositories.Interfaces;
using Moq;

namespace SP2026.UnitTests.ServicesTest
{
    public class UserServiceTests
    {
        private readonly Mock<IUserRepository> _userRepositoryMock = new();
        private readonly Mock<IRepository<User>> _userGenericRepositoryMock = new();
        private readonly UserService _sut;

        public UserServiceTests()
        {
            _sut = new UserService(_userRepositoryMock.Object, _userGenericRepositoryMock.Object);
        }

        private static User CreateValidUser(Guid? id = null, bool isAdmin = false) => new()
        {
            Id = id ?? Guid.NewGuid(),
            Name = "Test User",
            Email = "test@example.com",
            HashPassword = "hashed_password_123",
            IsAdmin = isAdmin
        };

        // ===== Failure cases =====

        [Fact]
        public async Task GetMe_When_UserIdIsEmpty_Expect_BusinessException()
        {
            await Should.ThrowAsync<BusinessException>(async () => await _sut.GetMe(Guid.Empty));
        }

        [Fact]
        public async Task GetMe_When_UserIdIsEmpty_Expect_RepositoryNeverCalled()
        {
            await Should.ThrowAsync<BusinessException>(async () => await _sut.GetMe(Guid.Empty));

            _userRepositoryMock.Verify(r => r.GetByIdAsync(It.IsAny<Guid>()), Times.Never);
        }

        [Fact]
        public async Task GetMe_When_UserNotFound_Expect_BusinessException()
        {
            var userId = Guid.NewGuid();
            _userRepositoryMock.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync((User?)null);

            await Should.ThrowAsync<BusinessException>(async () => await _sut.GetMe(userId));
        }

        // ===== Happy path =====

        [Fact]
        public async Task GetMe_When_UserExists_Expect_ReturnCorrectId()
        {
            var user = CreateValidUser();
            _userRepositoryMock.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);

            var result = await _sut.GetMe(user.Id);

            result.Id.ShouldBe(user.Id);
        }

        [Fact]
        public async Task GetMe_When_UserExists_Expect_ReturnCorrectName()
        {
            var user = CreateValidUser();
            user.Name = "Ion Popescu";
            _userRepositoryMock.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);

            var result = await _sut.GetMe(user.Id);

            result.Name.ShouldBe("Ion Popescu");
        }

        [Fact]
        public async Task GetMe_When_UserExists_Expect_ReturnCorrectEmail()
        {
            var user = CreateValidUser();
            user.Email = "ion.popescu@student.tuiasi.ro";
            _userRepositoryMock.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);

            var result = await _sut.GetMe(user.Id);

            result.Email.ShouldBe("ion.popescu@student.tuiasi.ro");
        }

        [Fact]
        public async Task GetMe_When_UserIsAdmin_Expect_ReturnIsAdminTrue()
        {
            var user = CreateValidUser(isAdmin: true);
            _userRepositoryMock.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);

            var result = await _sut.GetMe(user.Id);

            result.IsAdmin.ShouldBeTrue();
        }

        [Fact]
        public async Task GetMe_When_UserIsNotAdmin_Expect_ReturnIsAdminFalse()
        {
            var user = CreateValidUser(isAdmin: false);
            _userRepositoryMock.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);

            var result = await _sut.GetMe(user.Id);

            result.IsAdmin.ShouldBeFalse();
        }

        [Fact]
        public async Task GetMe_When_UserExists_Expect_RepositoryCalledExactlyOnceWithCorrectId()
        {
            var user = CreateValidUser();
            _userRepositoryMock.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);

            await _sut.GetMe(user.Id);

            _userRepositoryMock.Verify(r => r.GetByIdAsync(user.Id), Times.Once);
        }

        [Fact]
        public async Task GetAllAsync_When_UsersExist_Expect_ReturnMappedUsers()
        {
            var users = new[]
            {
                CreateValidUser(Guid.NewGuid(), isAdmin: false),
                CreateValidUser(Guid.NewGuid(), isAdmin: true)
            };

            users[0].Name = "User One";
            users[0].Email = "user.one@test.com";
            users[1].Name = "User Two";
            users[1].Email = "user.two@test.com";

            _userGenericRepositoryMock
                .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<User, bool>>>() ))
                .ReturnsAsync(users);

            var result = await _sut.GetAllAsync();

            result.Count().ShouldBe(2);
            result.ShouldContain(u => u.Name == "User One" && u.Email == "user.one@test.com" && !u.IsAdmin);
            result.ShouldContain(u => u.Name == "User Two" && u.Email == "user.two@test.com" && u.IsAdmin);
        }

        [Fact]
        public async Task SetAdminAsync_When_UserExists_Expect_UpdateAndSaveCalled()
        {
            var user = CreateValidUser();
            _userGenericRepositoryMock.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);

            await _sut.SetAdminAsync(user.Id, true);

            user.IsAdmin.ShouldBeTrue();
            _userGenericRepositoryMock.Verify(r => r.Update(user), Times.Once);
            _userGenericRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task DeleteUserAsync_When_UserDeletesOwnAccount_Expect_BusinessException()
        {
            var userId = Guid.NewGuid();

            await Should.ThrowAsync<BusinessException>(async () => await _sut.DeleteUserAsync(userId, userId));
        }
    }
}