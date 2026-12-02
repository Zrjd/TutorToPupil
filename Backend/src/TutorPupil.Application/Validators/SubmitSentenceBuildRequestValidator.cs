using FluentValidation;
using TutorPupil.Application.Requests;

namespace TutorPupil.Application.Validators;

public class SubmitSentenceBuildRequestValidator : AbstractValidator<SubmitSentenceBuildRequest>
{
    public SubmitSentenceBuildRequestValidator()
    {
        RuleFor(x => x.Answers)
            .NotEmpty().WithMessage("Передайте хотя бы один ответ.");

        RuleForEach(x => x.Answers).ChildRules(answer =>
        {
            answer.RuleFor(a => a.ItemId)
                .GreaterThan(0).WithMessage("Идентификатор предложения должен быть положительным.");

            answer.RuleFor(a => a.SelectedWordIds)
                .NotEmpty().WithMessage("Выберите хотя бы одно слово.");

            answer.RuleForEach(a => a.SelectedWordIds)
                .GreaterThan(0).WithMessage("Идентификатор слова должен быть положительным.");
        });
    }
}
