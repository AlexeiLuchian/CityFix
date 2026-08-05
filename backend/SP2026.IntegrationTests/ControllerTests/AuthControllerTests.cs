using System.Net;
using System.Net.Http.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using System.Reflection;
using Microsoft.AspNetCore.RateLimiting;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using SP2026.IntegrationTests.Common;
using Xunit;

namespace SP2026.IntegrationTests.ControllerTests
{
    // These auth integration tests should run sequentially.
    // The API enforces a rate limit of 5 login attempts per minute,
    // so running the full auth suite in parallel can trigger 429 TooManyRequests.
    public class AuthControllerTests(IntegrationTestFactory factory) : BaseIntegrationTest(factory)
    {
        private string CreateJwtToken(Guid userId, string tokenType, DateTime expiresUtc)
        {
            using var scope = Factory.Services.CreateScope();
            var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, AuthHelper.TestEmail),
                new Claim(ClaimTypes.Name, "Integration Tester"),
                new Claim("token_type", tokenType)
            };

            var token = new JwtSecurityToken(
                issuer: configuration["Jwt:Issuer"],
                audience: configuration["Jwt:Audience"],
                claims: claims,
                expires: expiresUtc,
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        [Fact]
        public async Task Login_ValidCredentials_ReturnsOk()
        {
            var model = new { Email = AuthHelper.TestEmail, Password = AuthHelper.TestPassword };
            var response = await CreateAnonymousClient().PostAsJsonAsync("/api/auth/login", model);
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            body.GetProperty("userName").GetString().Should().NotBeNullOrWhiteSpace();
            Guid.Parse(body.GetProperty("userId").GetString()!).Should().Be(Factory.TestUserId);

            response.Headers.TryGetValues("Set-Cookie", out var setCookies).Should().BeTrue();
            setCookies!.Any(s => s.StartsWith("X-Access-Token=", StringComparison.OrdinalIgnoreCase)).Should().BeTrue();
            setCookies!.Any(s => s.StartsWith("X-Refresh-Token=", StringComparison.OrdinalIgnoreCase)).Should().BeTrue();
        }

        [Fact]
        public async Task Login_InvalidCredentials_ReturnsBadRequest()
        {
            var model = new { Email = AuthHelper.TestEmail, Password = "WrongPassword!" };
            var response = await CreateAnonymousClient().PostAsJsonAsync("/api/auth/login", model);
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            response.Headers.Contains("Set-Cookie").Should().BeFalse();

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            body.GetProperty("message").GetString().Should().Be("Invalid email or password");
        }

        [Fact]
        public void AuthController_HasEnableRateLimitingAttribute_OnLoginRegisterForgotPassword()
        {
            var controllerType = typeof(SP2026.WebApi.Controllers.AuthController);

            var login = controllerType.GetMethod("Login", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
            var register = controllerType.GetMethod("Register", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
            var forgot = controllerType.GetMethod("ForgotPassword", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);

            login.Should().NotBeNull();
            register.Should().NotBeNull();
            forgot.Should().NotBeNull();

            var loginAttr = login!.GetCustomAttribute<EnableRateLimitingAttribute>();
            var registerAttr = register!.GetCustomAttribute<EnableRateLimitingAttribute>();
            var forgotAttr = forgot!.GetCustomAttribute<EnableRateLimitingAttribute>();

            loginAttr.Should().NotBeNull();
            registerAttr.Should().NotBeNull();
            forgotAttr.Should().NotBeNull();

            loginAttr!.PolicyName.Should().Be("login");
            registerAttr!.PolicyName.Should().Be("login");
            forgotAttr!.PolicyName.Should().Be("login");
        }

        [Fact]
        public async Task Logout_Anonymous_ReturnsUnauthorized()
        {
            var response = await CreateAnonymousClient().PostAsJsonAsync("/api/auth/logout", new { });
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Logout_Authenticated_ReturnsOk()
        {
            var response = await HttpClient.PostAsJsonAsync("/api/auth/logout", new { });
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            body.GetProperty("message").GetString().Should().Be("Logged out");
        }

        [Fact]
        public async Task Logout_Authenticated_DeletesCookies()
        {
            var loginResponse = await HttpClient.PostAsJsonAsync("/api/auth/login", new
            {
                Email = AuthHelper.TestEmail,
                Password = AuthHelper.TestPassword
            });
            loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            var response = await HttpClient.PostAsJsonAsync("/api/auth/logout", new { });

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            response.Headers.TryGetValues("Set-Cookie", out var setCookies).Should().BeTrue();
            setCookies!.Any(s => s.StartsWith("X-Access-Token=", System.StringComparison.OrdinalIgnoreCase)).Should().BeTrue();
            setCookies!.Any(s => s.StartsWith("X-Refresh-Token=", System.StringComparison.OrdinalIgnoreCase)).Should().BeTrue();

            var protectedAfterLogout = await HttpClient.GetAsync($"/api/users/me?userId={Factory.TestUserId}");
            protectedAfterLogout.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        private string CreateResetToken(string email)
        {
            using var scope = Factory.Services.CreateScope();
            var provider = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
            var protector = provider.CreateProtector("PasswordReset").ToTimeLimitedDataProtector();
            return protector.Protect(email, TimeSpan.FromHours(1));
        }

        [Fact]
        public async Task ForgotPassword_ReturnsOk()
        {
            var response = await CreateAnonymousClient().PostAsJsonAsync("/api/auth/forgotPassword", new { Email = "noone@cityfix.local" });
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            body.GetProperty("message").GetString().Should().Be("If the email exists, a reset token has been generated.");
        }

        [Fact]
        public async Task ResetPassword_Valid_ReturnsOk()
        {
            var email = AuthHelper.TestEmail;
            var newPassword = "NewPassword123!";
            var token = CreateResetToken(email);

            var anon = CreateAnonymousClient();
            var response = await anon.PostAsJsonAsync("/api/auth/resetPassword", new
            {
                Email = email,
                Token = token,
                NewPassword = newPassword
            });

            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var loginResponse = await anon.PostAsJsonAsync("/api/auth/login", new
            {
                Email = email,
                Password = newPassword
            });
            loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            var oldPasswordLogin = await anon.PostAsJsonAsync("/api/auth/login", new
            {
                Email = email,
                Password = AuthHelper.TestPassword
            });
            oldPasswordLogin.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            body.GetProperty("message").GetString().Should().Be("Password has been reset successfully.");
        }

        [Fact]
        public async Task ResetPassword_InvalidToken_ReturnsBadRequest()
        {
            var anon = CreateAnonymousClient();
            var response = await anon.PostAsJsonAsync("/api/auth/resetPassword", new
            {
                Email = AuthHelper.TestEmail,
                Token = "invalid-token",
                NewPassword = "Whatever123!"
            });

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            body.GetProperty("message").GetString().Should().Be("Invalid or expired password reset request.");
        }

        [Fact]
        public async Task RefreshToken_ExpiredToken_ReturnsUnauthorized()
        {
            var expiredToken = CreateJwtToken(Factory.TestUserId, "refresh", DateTime.UtcNow.AddMinutes(-5));
            var client = CreateAnonymousClient();

            var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refreshToken");
            request.Headers.Add("Cookie", $"X-Refresh-Token={expiredToken}");

            var response = await client.SendAsync(request);
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            body.GetProperty("message").GetString().Should().Contain("JWT validation failed");
        }

        [Fact]
        public async Task RefreshToken_WrongTokenType_ReturnsBadRequest()
        {
            var accessToken = CreateJwtToken(Factory.TestUserId, "access", DateTime.UtcNow.AddMinutes(10));
            var client = CreateAnonymousClient();

            var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refreshToken");
            request.Headers.Add("Cookie", $"X-Refresh-Token={accessToken}");

            var response = await client.SendAsync(request);
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            body.GetProperty("message").GetString().Should().Be("Token is not a refresh token");
        }

        [Fact]
        public async Task Register_NewUser_ReturnsOk()
        {
            var anon = CreateAnonymousClient();
            var email = $"user+{Guid.NewGuid():N}@cityfix.local";
            var model = new { Name = "u" + Guid.NewGuid().ToString("N").Substring(0, 8), Email = email, Password = "Password123!" };
            var response = await anon.PostAsJsonAsync("/api/auth/register", model);
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            // verify persisted
            var user = await DbContext.Users.SingleOrDefaultAsync(u => u.Email == email);
            user.Should().NotBeNull();

            var login = await anon.PostAsJsonAsync("/api/auth/login", new { Email = email, Password = "Password123!" });
            login.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task Register_SameName_DifferentEmail_ReturnsOk_AndPersistsBothUsers()
        {
            var anon = CreateAnonymousClient();
            var name = $"same-{Guid.NewGuid():N}"[..12];
            var email1 = $"same1+{Guid.NewGuid():N}@cityfix.local";
            var email2 = $"same2+{Guid.NewGuid():N}@cityfix.local";

            var first = await anon.PostAsJsonAsync("/api/auth/register", new { Name = name, Email = email1, Password = "Password123!" });
            first.StatusCode.Should().Be(HttpStatusCode.OK);

            var second = await anon.PostAsJsonAsync("/api/auth/register", new { Name = name, Email = email2, Password = "Password123!" });
            second.StatusCode.Should().Be(HttpStatusCode.OK);

            var usersWithName = await DbContext.Users.CountAsync(u => u.Name == name);
            usersWithName.Should().Be(2);
        }

        [Fact]
        public async Task Register_DuplicateEmail_ReturnsBadRequest()
        {
            var anon = CreateAnonymousClient();
            var model = new { Name = "AnotherName", Email = AuthHelper.TestEmail, Password = "Password123!" };
            var response = await anon.PostAsJsonAsync("/api/auth/register", model);
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            var count = await DbContext.Users.CountAsync(u => u.Email == AuthHelper.TestEmail);
            count.Should().Be(1);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            body.GetProperty("errors").GetProperty("Email").EnumerateArray().Single().GetString().Should().Be("Email already taken");
        }

        [Fact]
        public async Task RefreshToken_MissingCookie_ReturnsUnauthorized()
        {
            var anon = CreateAnonymousClient();
            var response = await anon.PostAsync("/api/auth/refreshToken", null);
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

            var body = await response.Content.ReadAsStringAsync();
            body.Should().Be("Refresh token missing from cookies.");
        }

        [Fact]
        public async Task RefreshToken_Valid_ReturnsOk()
        {
            var client = Factory.CreateClient();
            var tokens = await AuthHelper.AuthenticateAsync(client);

            // send cookie header so controller sees the refresh cookie
            var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refreshToken");
            request.Headers.Add("Cookie", $"X-Refresh-Token={tokens.RefreshToken}");

            var response = await client.SendAsync(request);
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            body.GetProperty("userName").GetString().Should().NotBeNullOrWhiteSpace();
            Guid.Parse(body.GetProperty("userId").GetString()!).Should().Be(Factory.TestUserId);

            // verify new tokens were returned and Set-Cookie contains new tokens
            response.Headers.TryGetValues("Set-Cookie", out var setCookies).Should().BeTrue();
            setCookies!.Any(s => s.StartsWith("X-Access-Token=", System.StringComparison.OrdinalIgnoreCase)).Should().BeTrue();
            setCookies!.Any(s => s.StartsWith("X-Refresh-Token=", System.StringComparison.OrdinalIgnoreCase)).Should().BeTrue();
        }
    }
}
