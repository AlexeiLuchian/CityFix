using Xunit;
using Shouldly;
using SP2026.Business.Validators;
using SP2026.Business.Models;

namespace SP2026.UnitTests.ValidationsTest;

public class LoginModelValidatorTests
{
    [Fact]
    public void Validate_ValidModel_Passes()
    {
        var model = new LoginModel
        {
            Email = "a@b.com",
            Password = "secret"
        };

        var validator = new LoginModelValidator();
        var result = validator.Validate(model);

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Validate_MissingEmail_Fails()
    {
        var model = new LoginModel
        {
            Email = string.Empty,
            Password = "secret"
        };

        var validator = new LoginModelValidator();
        var result = validator.Validate(model);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Email");
    }

    [Fact]
    public void Validate_InvalidEmail_Fails()
    {
        var model = new LoginModel
        {
            Email = "not-an-email",
            Password = "secret"
        };

        var validator = new LoginModelValidator();
        var result = validator.Validate(model);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Email");
    }

    [Fact]
    public void Validate_MissingPassword_Fails()
    {
        var model = new LoginModel
        {
            Email = "a@b.com",
            Password = string.Empty
        };

        var validator = new LoginModelValidator();
        var result = validator.Validate(model);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Password");
    }
}
