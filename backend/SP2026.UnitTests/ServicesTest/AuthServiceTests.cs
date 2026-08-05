using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Moq;
using Shouldly;
using SP2026.Business.Exceptions;
using SP2026.Business.Exceptions.TokenExceptions;
using SP2026.Business.Interfaces;
using SP2026.Business.Models;
using SP2026.Business.Services;
using SP2026.Infrastructure.Entities;
using SP2026.Infrastructure.Interfaces;
using SP2026.Infrastructure.Repositories.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SP2026.UnitTests.ServicesTest
{
    public class AuthServiceTests
    {
        private readonly Mock<IRepository<User>> _userRepositoryMock = new();
        private readonly Mock<IEncryptService> _encryptServiceMock = new();
        private readonly IDataProtectionProvider _dataProtectionProvider = new EphemeralDataProtectionProvider();
        private readonly Mock<IEmailService> _emailServiceMock = new();
        private readonly IConfiguration _configuration = BuildTestConfiguration();
        private readonly AuthService _sut;

        public AuthServiceTests()
        {
            // Setup EmailService mock pentru a nu arunca NullReferenceException
            _emailServiceMock
                .Setup(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
                .Returns(Task.CompletedTask);

            _sut = new AuthService(
                _userRepositoryMock.Object,
                _configuration,
                _encryptServiceMock.Object,
                _dataProtectionProvider,
                _emailServiceMock.Object);
        }

        private static IConfiguration BuildTestConfiguration() =>
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Jwt:Key"] = "ThisIsATestSecretKeyForJwtSigning1234567890",
                    ["Jwt:Issuer"] = "TestIssuer",
                    ["Jwt:Audience"] = "TestAudience",
                    ["Jwt:ExpireMinutes"] = "15",
                    ["Jwt:RefreshExpireDays"] = "7"
                })
                .Build();

        private static User CreateValidUser(Guid? id = null, string? hashPassword = null, bool isAdmin = false) => new()
        {
            Id = id ?? Guid.NewGuid(),
            Name = "Test User",
            Email = "test@student.tuiasi.ro",
            HashPassword = hashPassword ?? "hashed_password_123",
            IsAdmin = isAdmin
        };

        // ===== RegisterAsync =====

        [Fact]
        public async Task RegisterAsync_When_EmailAlreadyExists_Expect_BusinessException()
        {
            var model = new RegisterModel { Name = "NewUser", Email = "existing@test.com", Password = "password12345" };
            _userRepositoryMock
                .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>()))
                .ReturnsAsync(new List<User> { CreateValidUser() });

            await Should.ThrowAsync<BusinessException>(async () => await _sut.RegisterAsync(model));
        }

        [Fact]
        public async Task RegisterAsync_When_ValidModel_Expect_AddAndSaveCalled_WithEncryptedPassword()
        {
            var model = new RegisterModel { Name = "NewUser", Email = "new@test.com", Password = "password12345" };

            _userRepositoryMock
                .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>()))
                .ReturnsAsync(new List<User>());
            _encryptServiceMock.Setup(e => e.EncryptPassword(model.Password)).Returns("hashed_value_xyz");

            await _sut.RegisterAsync(model);

            _userRepositoryMock.Verify(r => r.AddAsync(It.Is<User>(u =>
                u.Name == model.Name &&
                u.Email == model.Email &&
                u.HashPassword == "hashed_value_xyz" &&
                u.IsAdmin == false)), Times.Once);
            _userRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        // ===== LoginAsync =====

        [Fact]
        public async Task LoginAsync_When_UserNotFound_Expect_BusinessException()
        {
            var model = new LoginModel { Email = "notfound@test.com", Password = "somepassword" };
            _userRepositoryMock
                .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>()))
                .ReturnsAsync(new List<User>());

            await Should.ThrowAsync<BusinessException>(async () => await _sut.LoginAsync(model));
        }

        [Fact]
        public async Task LoginAsync_When_PasswordIncorrect_Expect_BusinessException()
        {
            var user = CreateValidUser();
            var model = new LoginModel { Email = user.Email, Password = "wrongpassword" };
            _userRepositoryMock
                .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>()))
                .ReturnsAsync(new List<User> { user });
            _encryptServiceMock.Setup(e => e.VerifyPassword(model.Password, user.HashPassword)).Returns(false);

            await Should.ThrowAsync<BusinessException>(async () => await _sut.LoginAsync(model));
        }

        [Fact]
        public async Task LoginAsync_When_ValidCredentials_Expect_ReturnAuthResponseWithTokens()
        {
            var user = CreateValidUser();
            var model = new LoginModel { Email = user.Email, Password = "correctpassword" };
            _userRepositoryMock
                .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>()))
                .ReturnsAsync(new List<User> { user });
            _encryptServiceMock.Setup(e => e.VerifyPassword(model.Password, user.HashPassword)).Returns(true);

            var result = await _sut.LoginAsync(model);

            result.AccessToken.ShouldNotBeNullOrWhiteSpace();
            result.RefreshToken.ShouldNotBeNullOrWhiteSpace();
            result.UserName.ShouldBe(user.Name);
            result.UserId.ShouldBe(user.Id.ToString());
        }

        [Fact]
        public async Task LoginAsync_When_UserIsAdmin_Expect_TokenContainsAdminRole()
        {
            var user = CreateValidUser(isAdmin: true);
            var model = new LoginModel { Email = user.Email, Password = "correctpassword" };
            _userRepositoryMock
                .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>()))
                .ReturnsAsync(new List<User> { user });
            _encryptServiceMock.Setup(e => e.VerifyPassword(model.Password, user.HashPassword)).Returns(true);

            var result = await _sut.LoginAsync(model);

            var handler = new JwtSecurityTokenHandler();
            var jwt = handler.ReadJwtToken(result.AccessToken);
            jwt.Claims.ShouldContain(c => c.Type == ClaimTypes.Role && c.Value == "Admin");
        }

        // ===== RefreshAsync =====

        [Fact]
        public async Task RefreshAsync_When_TokenIsEmpty_Expect_InvalidTokenException()
        {
            await Should.ThrowAsync<InvalidTokenException>(async () => await _sut.RefreshAsync(""));
        }

        [Fact]
        public async Task RefreshAsync_When_TokenIsWhitespace_Expect_InvalidTokenException()
        {
            await Should.ThrowAsync<InvalidTokenException>(async () => await _sut.RefreshAsync("   "));
        }

        [Fact]
        public async Task RefreshAsync_When_TokenSignatureIsInvalid_Expect_InvalidTokenException()
        {
            var fakeToken = new JwtSecurityTokenHandler().WriteToken(
                new JwtSecurityToken(issuer: "TestIssuer", audience: "TestAudience", expires: DateTime.UtcNow.AddDays(1)));

            await Should.ThrowAsync<InvalidTokenException>(async () => await _sut.RefreshAsync(fakeToken));
        }

        [Fact]
        public async Task RefreshAsync_When_TokenIsAccessTokenNotRefresh_Expect_InvalidRefreshTokenTypeException()
        {
            var user = CreateValidUser();
            _userRepositoryMock
                .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>()))
                .ReturnsAsync(new List<User> { user });
            _encryptServiceMock.Setup(e => e.VerifyPassword(It.IsAny<string>(), It.IsAny<string>())).Returns(true);

            var loginResult = await _sut.LoginAsync(new LoginModel { Email = user.Email, Password = "any" });

            await Should.ThrowAsync<InvalidRefreshTokenTypeException>(async () =>
                await _sut.RefreshAsync(loginResult.AccessToken));
        }

        [Fact]
        public async Task RefreshAsync_When_TokenHasNoTokenTypeClaim_Expect_InvalidRefreshTokenTypeException()
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("ThisIsATestSecretKeyForJwtSigning1234567890"));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var tokenWithoutTypeClaim = new JwtSecurityToken(
                issuer: "TestIssuer",
                audience: "TestAudience",
                claims: new[] { new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString()) },
                expires: DateTime.UtcNow.AddMinutes(15),
                signingCredentials: credentials);
            var tokenString = new JwtSecurityTokenHandler().WriteToken(tokenWithoutTypeClaim);

            await Should.ThrowAsync<InvalidRefreshTokenTypeException>(async () =>
                await _sut.RefreshAsync(tokenString));
        }

        [Fact]
        public async Task RefreshAsync_When_UserNoLongerExists_Expect_BusinessException()
        {
            var user = CreateValidUser();
            _userRepositoryMock
                .SetupSequence(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>()))
                .ReturnsAsync(new List<User> { user })
                .ReturnsAsync(new List<User>());
            _encryptServiceMock.Setup(e => e.VerifyPassword(It.IsAny<string>(), It.IsAny<string>())).Returns(true);

            var loginResult = await _sut.LoginAsync(new LoginModel { Email = user.Email, Password = "any" });

            await Should.ThrowAsync<BusinessException>(async () => await _sut.RefreshAsync(loginResult.RefreshToken));
        }

        [Fact]
        public async Task RefreshAsync_When_ValidRefreshToken_Expect_ReturnNewAuthResponse()
        {
            var user = CreateValidUser();
            _userRepositoryMock
                .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>()))
                .ReturnsAsync(new List<User> { user });
            _encryptServiceMock.Setup(e => e.VerifyPassword(It.IsAny<string>(), It.IsAny<string>())).Returns(true);

            var loginResult = await _sut.LoginAsync(new LoginModel { Email = user.Email, Password = "any" });

            var refreshResult = await _sut.RefreshAsync(loginResult.RefreshToken);

            refreshResult.AccessToken.ShouldNotBeNullOrWhiteSpace();
            refreshResult.UserId.ShouldBe(user.Id.ToString());
        }

        // ===== EmailExistsAsync / NameExistsAsync =====

        [Fact]
        public async Task EmailExistsAsync_When_EmailExists_Expect_ReturnTrue()
        {
            _userRepositoryMock
                .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>()))
                .ReturnsAsync(new List<User> { CreateValidUser() });

            var result = await _sut.EmailExistsAsync("any@test.com");

            result.ShouldBeTrue();
        }

        [Fact]
        public async Task EmailExistsAsync_When_EmailDoesNotExist_Expect_ReturnFalse()
        {
            _userRepositoryMock
                .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>()))
                .ReturnsAsync(new List<User>());

            var result = await _sut.EmailExistsAsync("nobody@test.com");

            result.ShouldBeFalse();
        }

        [Fact]
        public async Task NameExistsAsync_When_NameExists_Expect_ReturnTrue()
        {
            _userRepositoryMock
                .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>()))
                .ReturnsAsync(new List<User> { CreateValidUser() });

            var result = await _sut.NameExistsAsync("anyname");

            result.ShouldBeTrue();
        }


        [Fact]
        public async Task NameExistsAsync_When_NameDoesNotExist_Expect_ReturnFalse()
        {
            _userRepositoryMock
                .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<User, bool>>>()))
                .ReturnsAsync(new List<User>());

            var result = await _sut.NameExistsAsync("nobody");

            result.ShouldBeFalse();
        }

        private string CreateResetToken(string email, DateTimeOffset expiration)
        {
            var protector = _dataProtectionProvider
                .CreateProtector("PasswordReset")
                .ToTimeLimitedDataProtector();
            return Uri.EscapeDataString(protector.Protect(email, expiration));
        }

        // ===== ForgotPasswordAsync =====

        [Fact]
        public async Task ForgotPasswordAsync_When_UserNotFound_Expect_NoEmailSent()
        {
            _userRepositoryMock
                .Setup(r => r.GetAllAsync())
                .ReturnsAsync(new List<User>());

            await _sut.ForgotPasswordAsync("notfound@test.com");

            // Verifies SendEmailAsync was not called
            _emailServiceMock.Verify(
                e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
        }

        [Fact]
        public async Task ForgotPasswordAsync_When_UserExists_Expect_EmailSent()
        {
            var user = CreateValidUser();
            _userRepositoryMock
                .Setup(r => r.GetAllAsync())
                .ReturnsAsync(new List<User> { user });

            await _sut.ForgotPasswordAsync(user.Email);

            // Verifies SendEmailAsync was called exactly once
            _emailServiceMock.Verify(
                e => e.SendEmailAsync(
                    It.Is<string>(email => email == user.Email),
                    It.Is<string>(subject => subject == "Password Reset Request"),
                    It.IsAny<string>()),
                Times.Once);
        }

        [Fact]
        public async Task ForgotPasswordAsync_When_UserExists_Expect_EmailBodyContainsResetLink()
        {
            var user = CreateValidUser();
            _userRepositoryMock
                .Setup(r => r.GetAllAsync())
                .ReturnsAsync(new List<User> { user });

            string capturedEmailBody = string.Empty;
            _emailServiceMock
                .Setup(e => e.SendEmailAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()))
                .Callback<string, string, string>((email, subject, body) =>
                {
                    capturedEmailBody = body;
                })
                .Returns(Task.CompletedTask);

            await _sut.ForgotPasswordAsync(user.Email);

            capturedEmailBody.ShouldContain("reset-password");
            capturedEmailBody.ShouldContain(user.Email);
        }

        // ===== ResetPasswordAsync =====

        [Fact]
        public async Task ResetPasswordAsync_When_InvalidToken_Expect_Exception()
        {
            var model = new ResetPasswordModel 
            { 
                Email = "test@test.com",
                Token = "invalid_token",
                NewPassword = "newpassword123"
            };

            await Should.ThrowAsync<Exception>(async () => await _sut.ResetPasswordAsync(model));
        }

        [Fact]
        public async Task ResetPasswordAsync_When_UserNotFound_Expect_Exception()
        {
            var encodedToken = CreateResetToken("test@test.com", DateTimeOffset.UtcNow.AddHours(1));

            var model = new ResetPasswordModel
            {
                Email = "test@test.com",
                Token = encodedToken,
                NewPassword = "newpassword123"
            };

            _userRepositoryMock
                .Setup(r => r.GetAllAsync())
                .ReturnsAsync(new List<User>());

            await Should.ThrowAsync<Exception>(async () => await _sut.ResetPasswordAsync(model));
        }

        [Fact]
        public async Task ResetPasswordAsync_When_ValidToken_Expect_PasswordUpdated()
        {
            var user = CreateValidUser();
            var newPassword = "newpassword123";
            var encodedToken = CreateResetToken(user.Email, DateTimeOffset.UtcNow.AddHours(1));

            var model = new ResetPasswordModel
            {
                Email = user.Email,
                Token = encodedToken,
                NewPassword = newPassword
            };

            _userRepositoryMock
                .Setup(r => r.GetAllAsync())
                .ReturnsAsync(new List<User> { user });
            _encryptServiceMock
                .Setup(e => e.EncryptPassword(newPassword))
                .Returns("encrypted_new_password");

            await _sut.ResetPasswordAsync(model);

            _userRepositoryMock.Verify(r => r.Update(It.IsAny<User>()), Times.Once);
            _userRepositoryMock.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task ResetPasswordAsync_When_TokenExpired_Expect_Exception()
        {
            var user = CreateValidUser();
            // Create expired token (1 hour in the past)
            var encodedToken = CreateResetToken(user.Email, DateTimeOffset.UtcNow.AddHours(-1));

            var model = new ResetPasswordModel
            {
                Email = user.Email,
                Token = encodedToken,
                NewPassword = "newpassword123"
            };

            await Should.ThrowAsync<Exception>(async () => await _sut.ResetPasswordAsync(model));
        }
    }
}