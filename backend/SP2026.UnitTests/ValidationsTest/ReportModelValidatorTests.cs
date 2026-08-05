using Xunit;
using Shouldly;
using SP2026.Business.Validators;
using SP2026.Business.Models;
using SP2026.Infrastructure.Enums;

namespace SP2026.UnitTests.ValidationsTest;

public class ReportModelValidatorTests
{
    [Fact]
    public void Validate_ValidModel_Passes()
    {
        var model = new ReportModel
        {
            Title = "A title",
            Location = "Somewhere",
            Description = "Description",
            Category = CategoryEnum.Roads
        };

        var validator = new ReportModelValidator();
        var result = validator.Validate(model);

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Validate_MissingTitle_Fails()
    {
        var model = new ReportModel
        {
            Title = string.Empty,
            Location = "Somewhere",
            Description = "Description",
            Category = CategoryEnum.Roads
        };

        var validator = new ReportModelValidator();
        var result = validator.Validate(model);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(x => x.PropertyName == "Title");
    }

    [Fact]
    public void Validate_InvalidCategory_Fails()
    {
        var model = new ReportModel
        {
            Title = "A title",
            Location = "Somewhere",
            Description = "Description",
            Category = (CategoryEnum)999
        };

        var validator = new ReportModelValidator();
        var result = validator.Validate(model);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(x => x.PropertyName == "Category");
    }
}
