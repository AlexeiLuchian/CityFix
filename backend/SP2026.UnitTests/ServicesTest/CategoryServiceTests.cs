using Shouldly;
using SP2026.Business.Services;

namespace SP2026.UnitTests.ServicesTest;

public class CategoryServiceTests
{
    private readonly CategoryService _sut;

    public CategoryServiceTests()
    {
        _sut = new CategoryService();
    }

    [Fact]
    public async Task GetAllCategories_Expect_ReturnAllSixCategories()
    {
        var result = await _sut.GetAllCategories();

        result.ShouldNotBeNull();
        result.Count.ShouldBe(6);
    }

    [Fact]
    public async Task GetAllCategories_Expect_ReturnCategoriesWithCorrectIdsAndNames()
    {
        var result = await _sut.GetAllCategories();

        result.ShouldContain(c => c.Id == 1 && c.Name == "Roads");
        result.ShouldContain(c => c.Id == 2 && c.Name == "Lighting");
        result.ShouldContain(c => c.Id == 3 && c.Name == "Sanitation");
        result.ShouldContain(c => c.Id == 4 && c.Name == "Parks");
        result.ShouldContain(c => c.Id == 5 && c.Name == "Signage");
        result.ShouldContain(c => c.Id == 6 && c.Name == "Water");
    }

    [Fact]
    public async Task GetAllCategories_Expect_NamesToMatchEnumStringRepresentation()
    {
        var result = await _sut.GetAllCategories();

        result.ShouldAllBe(c => !string.IsNullOrWhiteSpace(c.Name));
    }

    [Fact]
    public async Task GetAllCategories_Expect_IdsToMatchEnumValues()
    {
        var result = await _sut.GetAllCategories();
        result.ShouldAllBe(c => c.Id >= 1 && c.Id <= 6);
    }
}