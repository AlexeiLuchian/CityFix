using SP2026.Business.Interfaces;
using SP2026.Infrastructure.Enums;

namespace SP2026.Business.Services;

public class CategoryService : ICategoryService
{
    public Task<List<(int Id, string Name)>> GetAllCategories()
    {
        var categories = Enum.GetValues<CategoryEnum>()
            .Select(c => ((int)c, c.ToString()))
            .ToList();

        return Task.FromResult(categories);
    }
}