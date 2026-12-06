using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Resources;

namespace TutorPupil.Application.Validators;

/// <summary>Проверка полей регистрации до обращения к Identity.</summary>
public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    /// <summary>Максимальная длина полного имени.</summary>
    public const int MaxFullNameLength = 200;

    public RegisterRequestValidator(IOptions<IdentityOptions> identityOptions)
    {
        var passwordPolicy = identityOptions.Value.Password;

        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(AuthMessages.Get(AuthMessages.Keys.EmailRequired))
            .EmailAddress().WithMessage(AuthMessages.Get(AuthMessages.Keys.EmailInvalid));

        RuleFor(x => x.FullName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(AuthMessages.Get(AuthMessages.Keys.FullNameRequired))
            .MaximumLength(MaxFullNameLength)
            .WithMessage(AuthMessages.Get(AuthMessages.Keys.FullNameTooLong, MaxFullNameLength));

        RuleFor(x => x.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(AuthMessages.Get(AuthMessages.Keys.PasswordRequired))
            .MinimumLength(passwordPolicy.RequiredLength)
            .WithMessage(AuthMessages.Get(AuthMessages.Keys.PasswordTooShort, passwordPolicy.RequiredLength));

        RuleFor(x => x.Role)
            .Must(AuthRoles.IsAllowed)
            .WithMessage(AuthMessages.Get(AuthMessages.Keys.RoleInvalid));
    }
}
