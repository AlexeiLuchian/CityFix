using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SP2026.Business.Interfaces;
using SP2026.Infrastructure.Utils;
using System.Security.Claims;
using SP2026.Business.Models;

namespace SP2026.WebApi.Controllers;

[Route("api/users")]
[ApiController]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly ILogger<UsersController> _logger;
    private readonly IConfiguration _configuration;

    public UsersController(IUserService userService, ILogger<UsersController> logger, IConfiguration configuration)
    {
        _userService = userService;
        _logger = logger;
        _configuration = configuration;
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetMe([FromQuery] Guid userId)
    {
        _logger.LogInformation("\n\n\nGET Me - {UserInfo} - RequestedUserId: {RequestedUserId}\n\n\n", UserUtil.GetInfo(User), userId);
        var user = await _userService.GetMe(userId);

        return Ok(new
        {
            user.Id,
            user.Name,
            user.Email,
            IsAdmin = User.IsInRole("Admin")
        });
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        _logger.LogInformation("\n\n\nGET All Users - {UserInfo}\n\n\n", UserUtil.GetInfo(User));
        var users = await _userService.GetAllAsync();
        var adminEmails = _configuration.GetSection("AdminEmails").Get<string[]>() ?? Array.Empty<string>();

        return Ok(users.Select(u => new
        {
            u.Id,
            u.Name,
            u.Email,
            IsAdmin = u.IsAdmin || adminEmails.Contains(u.Email, StringComparer.OrdinalIgnoreCase)
        }));
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id}/admin")]
    public async Task<IActionResult> SetAdmin(Guid id, [FromBody] SetAdminModel model)
    {
        _logger.LogInformation("\n\n\nPUT Set Admin - {UserInfo} - Target: {Id}, IsAdmin: {IsAdmin}\n\n\n", UserUtil.GetInfo(User), id, model.IsAdmin);
        await _userService.SetAdminAsync(id, model.IsAdmin);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteUser(Guid id)
    {
        var currentAdminId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        _logger.LogInformation("\n\n\nDELETE User - {UserInfo} - Target: {Id}\n\n\n", UserUtil.GetInfo(User), id);
        await _userService.DeleteUserAsync(id, currentAdminId);
        return NoContent();
    }
}