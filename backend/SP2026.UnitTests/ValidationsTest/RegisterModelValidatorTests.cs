using Xunit;
using Moq;
using Shouldly;
using SP2026.Business.Validators;
using SP2026.Business.Interfaces;
using SP2026.Business.Models;

namespace SP2026.UnitTests.ValidationsTest;

public class RegisterModelValidatorTests
{
    [Fact]
    public async Task Validate_ValidModel_Passes()
    {
        var mockAuth = new Mock<IAuthService>();
        mockAuth.Setup(x => x.EmailExistsAsync(It.IsAny<string>())).ReturnsAsync(false);

        var validator = new RegisterModelValidator(mockAuth.Object);
        var model = new RegisterModel
        {
            Name = "validname",
            Email = "a@b.com",
            Password = "VeryLongPassword123"
        };

        var result = await validator.ValidateAsync(model);

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task Validate_EmailExists_Fails()
    {
        var mockAuth = new Mock<IAuthService>();
        mockAuth.Setup(x => x.EmailExistsAsync("taken@a.com")).ReturnsAsync(true);

        var validator = new RegisterModelValidator(mockAuth.Object);
        var model = new RegisterModel
        {
            Name = "validname",
            Email = "taken@a.com",
            Password = "VeryLongPassword123"
        };

        var result = await validator.ValidateAsync(model);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Email");
    }
}
