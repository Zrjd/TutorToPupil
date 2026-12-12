using FluentValidation;
using TutorPupil.Application.Requests;

namespace TutorPupil.Application.Validators;

public class CreateGapFillExerciseRequestValidator : AbstractValidator<CreateGapFillExerciseRequest>
{
    public const int MaxItems = 200;
    public const int MaxBlanksPerItem = 20;
    public const int MaxDistractorsPerItem = 50;
    private const string BlankMarker = "___";

    public CreateGapFillExerciseRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Название упражнения обязательно.")
            .MaximumLength(200).WithMessage("Название не может быть длиннее 200 символов.");

        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("Добавьте хотя бы одно предложение.")
            .Must(items => items.Count <= MaxItems)
            .WithMessage($"В упражнении не может быть больше {MaxItems} предложений.");

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.Text)
                .NotEmpty().WithMessage("Текст предложения обязателен.")
                .MaximumLength(1000).WithMessage("Текст не может быть длиннее 1000 символов.");

            item.RuleFor(i => i.Blanks)
                .NotEmpty().WithMessage("Добавьте хотя бы один пропуск.")
                .Must(blanks => blanks.Count <= MaxBlanksPerItem)
                .WithMessage($"В предложении не может быть больше {MaxBlanksPerItem} пропусков.");

            item.RuleFor(i => i)
                .Must(i => CountBlanks(i.Text) == (i.Blanks?.Count ?? 0))
                .WithName("Blanks")
                .WithMessage($"Количество пропусков {BlankMarker} в тексте должно совпадать с числом пропусков.");

            item.RuleFor(i => i.Distractors)
                .Must(d => d is null || d.All(word => !string.IsNullOrWhiteSpace(word)))
                .WithMessage("Лишнее слово не может быть пустым.")
                .Must(d => d is null || d.All(word => word.Length <= 200))
                .WithMessage("Лишнее слово не может быть длиннее 200 символов.")
                .Must(d => d is null || d.Count <= MaxDistractorsPerItem)
                .WithMessage($"В предложении не может быть больше {MaxDistractorsPerItem} лишних слов.");

            item.RuleForEach(i => i.Blanks).ChildRules(blank =>
            {
                blank.RuleFor(b => b.AcceptedAnswers)
                    .NotEmpty().WithMessage("Добавьте хотя бы один допустимый ответ.");

                blank.RuleForEach(b => b.AcceptedAnswers)
                    .NotEmpty().WithMessage("Допустимый ответ не может быть пустым.")
                    .MaximumLength(200).WithMessage("Допустимый ответ не может быть длиннее 200 символов.");
            });
        });
    }

    private static int CountBlanks(string? text) =>
        string.IsNullOrEmpty(text) ? 0 : text.Split(BlankMarker).Length - 1;
}
