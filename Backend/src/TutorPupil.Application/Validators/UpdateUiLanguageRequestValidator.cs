using FluentValidation;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Resources;

namespace TutorPupil.Application.Validators;

public class UpdateUiLanguageRequestValidator : AbstractValidator<UpdateUiLanguageRequest>
{
    public UpdateUiLanguageRequestValidator()
    {
        RuleFor(x => x.Language)
            .NotEmpty().WithMessage("Укажите язык интерфейса.")
            .Must(UiLanguages.IsSupported)
            .WithMessage("Язык интерфейса не поддерживается.");
    }
}
