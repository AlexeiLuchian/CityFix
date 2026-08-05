namespace SP2026.Business.Interfaces;

public interface ICategoryService
{
    Task<List<(int Id, string Name)>> GetAllCategories();
}
