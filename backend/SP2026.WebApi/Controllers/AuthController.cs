using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SP2026.Business.Interfaces;
using SP2026.Business.Models;
using SP2026.Infrastructure.Utils;
using Microsoft.AspNetCore.RateLimiting;
namespace SP2026.WebApi.Controllers;

[Route("api/auth")]
[ApiController]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    [EnableRateLimiting("login")]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterModel model)
    {
        _logger.LogInformation("\n\n\nPOST Register - {UserInfo} - Email: {Email}\n\n\n", UserUtil.GetInfo(User), model.Email);
        await _authService.RegisterAsync(model);
        return Ok();
    }

    [EnableRateLimiting("login")]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginModel model)
    {
        _logger.LogInformation("\n\n\nPOST Login - {UserInfo} - Email: {Email}\n\n\n", UserUtil.GetInfo(User), model.Email);
        var tokens = await _authService.LoginAsync(model);

        Response.Cookies.Append("X-Access-Token", tokens.AccessToken, new CookieOptions() { HttpOnly = true, Secure = true, SameSite = SameSiteMode.None});
        Response.Cookies.Append("X-Refresh-Token", tokens.RefreshToken, new CookieOptions() { HttpOnly = true, Secure = true, SameSite = SameSiteMode.None });

        return Ok(new {userName = tokens.UserName, userId = tokens.UserId });
    }

    [HttpPost("refreshToken")]
    public async Task<IActionResult> RefreshToken()
    {
        _logger.LogInformation("\n\n\nPOST RefreshToken - {UserInfo}\n\n\n", UserUtil.GetInfo(User));

        var refreshToken = Request.Cookies["X-Refresh-Token"];
        if (string.IsNullOrEmpty(refreshToken))
        {
            return Unauthorized("Refresh token missing from cookies.");
        }

        var tokens = await _authService.RefreshAsync(refreshToken);

        Response.Cookies.Append("X-Access-Token", tokens.AccessToken, new CookieOptions() { HttpOnly = true, Secure = true, SameSite = SameSiteMode.None});
        Response.Cookies.Append("X-Refresh-Token", tokens.RefreshToken, new CookieOptions() { HttpOnly = true, Secure = true, SameSite = SameSiteMode.None });

        return Ok(new { userName = tokens.UserName, userId = tokens.UserId });
    }

    [Authorize]
    [HttpPost("logout")]
    public IActionResult Logout()
    {
        _logger.LogInformation("\n\n\nPOST Logout - {UserInfo}\n\n\n", UserUtil.GetInfo(User));
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None
        };
        Response.Cookies.Delete("X-Access-Token", cookieOptions);
        Response.Cookies.Delete("X-Refresh-Token", cookieOptions);

        return Ok(new { message = "Logged out" });
    }

    [EnableRateLimiting("login")]
    [HttpPost("forgotPassword")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordModel model)
    {
        _logger.LogInformation("\n\n\nPOST ForgotPassword - {UserInfo} - Email: {Email}\n\n\n", UserUtil.GetInfo(User), model.Email);

        await _authService.ForgotPasswordAsync(model.Email);

        return Ok(new { message = "If the email exists, a reset token has been generated." });
    }

    [EnableRateLimiting("login")]
    [HttpPost("resetPassword")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordModel model)
    {
        _logger.LogInformation("\n\n\nPOST ResetPassword - {UserInfo} - Email: {Email}\n\n\n", UserUtil.GetInfo(User), model.Email);

        await _authService.ResetPasswordAsync(model);

        return Ok(new { message = "Password has been reset successfully." });
    }
}