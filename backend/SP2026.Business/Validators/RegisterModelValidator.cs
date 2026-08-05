using FluentValidation;
using SP2026.Business.Interfaces;
using SP2026.Business.Models;

namespace SP2026.Business.Validators;

public class RegisterModelValidator : AbstractValidator<RegisterModel>
{
    public RegisterModelValidator(IAuthService authService)
    {
        RuleFor(x => x.Name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Name is required!")
            .Length(3, 20).WithMessage("Name should have between 3 and 20 characters");

        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Email is required!")
            .EmailAddress().WithMessage("Invalid email format")
            .MaximumLength(254).WithMessage("Email is too long")
            .MustAsync(async (email, cancellation) => !await authService.EmailExistsAsync(email))
                .WithMessage("Email already taken");

        RuleFor(x => x.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Password is required!")
            .MinimumLength(12).WithMessage("The password must be longer than 12 characters")
            .MaximumLength(100).WithMessage("Password is too long");
    }
}