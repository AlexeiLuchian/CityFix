using FluentValidation;
using SP2026.Business.Models;
using SP2026.Infrastructure.Utils;

namespace SP2026.Business.Validators;

public class CommentModelValidator : AbstractValidator<CommentModel>
{
    public CommentModelValidator()
    {
        RuleFor(x => x.Content)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Comment cannot be empty!")
            .MaximumLength(Constants.Comment.ContentMaxLength)
                .WithMessage($"Comment cannot be longer than {Constants.Comment.ContentMaxLength} characters");
    }
}