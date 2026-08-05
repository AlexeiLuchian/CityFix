using FluentValidation;
using SP2026.Business.Models;
using SP2026.Infrastructure.Utils;

namespace SP2026.Business.Validators;

public class ReportModelValidator : AbstractValidator<ReportModel>
{
    public ReportModelValidator()
    {
        RuleFor(x => x.Title)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Title is required!")
            .MaximumLength(Constants.Report.TitleMaxLength)
                .WithMessage($"Title cannot be longer than {Constants.Report.TitleMaxLength} characters");

        RuleFor(x => x.Location)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Location is required!")
            .MaximumLength(Constants.Report.LocationMaxLength)
                .WithMessage($"Location cannot be longer than {Constants.Report.LocationMaxLength} characters");

        RuleFor(x => x.Description)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Description is required!")
            .MaximumLength(Constants.Report.DescriptionMaxLength)
                .WithMessage($"Description cannot be longer than {Constants.Report.DescriptionMaxLength} characters");

        RuleFor(x => x.Category)
            .IsInEnum().WithMessage("Category is not valid");
    }
}