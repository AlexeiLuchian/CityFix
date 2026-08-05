using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SP2026.Business.Interfaces;
using SP2026.Infrastructure.Utils;

namespace SP2026.WebApi.Controllers;

[Authorize]
[Route("api/categories")]
[ApiController]
public class CategoriesController : ControllerBase
{
    private readonly ICategoryService _categoryService;
    private readonly ILogger<CategoriesController> _logger;

    public CategoriesController(ICategoryService categoryService, ILogger<CategoriesController> logger)
    {
        _categoryService = categoryService;
        _logger = logger;
    }



    [HttpGet]
    public async Task<IActionResult> GetAsync()
    {
        _logger.LogInformation("\n\n\nGET All Categories - {UserInfo}\n\n\n", UserUtil.GetInfo(User));
        var categories = await _categoryService.GetAllCategories();
        return Ok(categories.Select(c => new { c.Id, c.Name }));
    }
}