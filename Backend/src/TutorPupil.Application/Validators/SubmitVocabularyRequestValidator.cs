using FluentValidation;
using TutorPupil.Application.Requests;

namespace TutorPupil.Application.Validators;

public class SubmitVocabularyRequestValidator : AbstractValidator<SubmitVocabularyRequest>
{
    public SubmitVocabularyRequestValidator()
    {
        RuleFor(x => x.Answers)
            .NotEmpty().WithMessage("Передайте хотя бы один ответ.");

        RuleForEach(x => x.Answers).ChildRules(answer =>
        {
            answer.RuleFor(a => a.ItemId)
                .GreaterThan(0).WithMessage("Идентификатор слова должен быть положительным.");

            answer.RuleFor(a => a.GivenText)
                .NotEmpty().WithMessage("Ответ не может быть пустым.")
                .MaximumLength(200).WithMessage("Ответ не может быть длиннее 200 символов.");
        });
    }
}
