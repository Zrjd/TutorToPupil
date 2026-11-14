// src/TutorPupil.Api/Validators/CreatePupilRequestValidator.cs
using FluentValidation;

namespace TutorPupil.Api.Validators;

public class CreatePupilRequestValidator : AbstractValidator<CreatePupilRequest>
{
    public CreatePupilRequestValidator()
    {
        // Имя не должно быть пустым и не длиннее 100 символов
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Имя репетитора обязательно для заполнения.")
            .MaximumLength(100).WithMessage("Имя не может быть длиннее 100 символов.");

        // контактные данные  обязателно
        RuleFor(x => x.ContactInfo)
            .NotEmpty().WithMessage("Необходимо указать предмет.");

      }
}
