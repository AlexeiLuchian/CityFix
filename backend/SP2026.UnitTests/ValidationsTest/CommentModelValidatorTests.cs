using Xunit;
using Shouldly;
using SP2026.Business.Validators;
using SP2026.Business.Models;

namespace SP2026.UnitTests.ValidationsTest;

public class CommentModelValidatorTests
{
    [Fact]
    public void Validate_ValidModel_Passes()
    {
        var model = new CommentModel
        {
            Content = "Nice",
        };

        var validator = new CommentModelValidator();
        var result = validator.Validate(model);

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Validate_EmptyContent_Fails()
    {
        var model = new CommentModel
        {
            Content = string.Empty
        };

        var validator = new CommentModelValidator();
        var result = validator.Validate(model);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Content");
    }
}
