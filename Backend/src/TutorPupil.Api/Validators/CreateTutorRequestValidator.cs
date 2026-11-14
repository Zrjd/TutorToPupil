// src/TutorPupil.Api/Validators/CreateTutorRequestValidator.cs
using FluentValidation;
using TutorPupil.Api.Controllers;

namespace TutorPupil.Api.Validators;

public class CreateTutorRequestValidator : AbstractValidator<CreateTutorRequest>
{
    public CreateTutorRequestValidator()
    {
        // Имя не должно быть пустым и не длиннее 100 символов
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Имя репетитора обязательно для заполнения.")
            .MaximumLength(100).WithMessage("Имя не может быть длиннее 100 символов.");

        // Предмет обязателен
        RuleFor(x => x.Subject)
            .NotEmpty().WithMessage("Необходимо указать предмет.");

        // Ставка должна быть строго больше нуля
        RuleFor(x => x.HourlyRate)
            .GreaterThan(0).WithMessage("Ставка за час должна быть больше нуля.");
    }
}
