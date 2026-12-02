using FluentValidation;
using TutorPupil.Application.Requests;

namespace TutorPupil.Application.Validators;

public class SubmitGapFillRequestValidator : AbstractValidator<SubmitGapFillRequest>
{
    public SubmitGapFillRequestValidator()
    {
        RuleFor(x => x.Answers)
            .NotEmpty().WithMessage("Передайте хотя бы один ответ.");

        RuleForEach(x => x.Answers).ChildRules(answer =>
        {
            answer.RuleFor(a => a.BlankId)
                .GreaterThan(0).WithMessage("Идентификатор пропуска должен быть положительным.");

            answer.RuleFor(a => a.GivenText)
                .NotEmpty().WithMessage("Ответ не может быть пустым.")
                .MaximumLength(200).WithMessage("Ответ не может быть длиннее 200 символов.");
        });
    }
}
