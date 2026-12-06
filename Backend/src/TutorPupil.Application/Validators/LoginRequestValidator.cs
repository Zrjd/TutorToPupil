using FluentValidation;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Resources;

namespace TutorPupil.Application.Validators;

/// <summary>Проверка полей входа до обращения к Identity.</summary>
public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(AuthMessages.Get(AuthMessages.Keys.EmailRequired))
            .EmailAddress().WithMessage(AuthMessages.Get(AuthMessages.Keys.EmailInvalid));

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage(AuthMessages.Get(AuthMessages.Keys.PasswordRequired));
    }
}
