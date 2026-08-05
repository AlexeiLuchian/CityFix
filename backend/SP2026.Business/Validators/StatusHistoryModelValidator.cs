using FluentValidation;
using SP2026.Business.Models;

namespace SP2026.Business.Validators;

public class StatusHistoryModelValidator : AbstractValidator<StatusHistoryModel>
{
    public StatusHistoryModelValidator()
    {
        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("Status is not valid");
    }
}