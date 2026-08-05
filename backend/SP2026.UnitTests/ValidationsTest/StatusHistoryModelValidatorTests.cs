using Xunit;
using Shouldly;
using SP2026.Business.Validators;
using SP2026.Business.Models;
using SP2026.Infrastructure.Enums;

namespace SP2026.UnitTests.ValidationsTest;

public class StatusHistoryModelValidatorTests
{
    [Fact]
    public void Validate_ValidStatus_Passes()
    {
        var model = new StatusHistoryModel
        {
            Status = StatusEnum.Submitted
        };

        var validator = new StatusHistoryModelValidator();
        var result = validator.Validate(model);

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Validate_InvalidStatus_Fails()
    {
        var model = new StatusHistoryModel
        {
            Status = (StatusEnum)999
        };

        var validator = new StatusHistoryModelValidator();
        var result = validator.Validate(model);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Status");
    }
}
