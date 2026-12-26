using FluentValidation;
using TutorPupil.Application.Requests;

namespace TutorPupil.Application.Validators;

public class CreateSentenceBuildExerciseRequestValidator : AbstractValidator<CreateSentenceBuildExerciseRequest>
{
    public const int MaxItems = 200;
    public const int MaxWordsPerItem = 50;
    public const int MaxOriginalLength = 1000;

    public CreateSentenceBuildExerciseRequestValidator()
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
            item.RuleFor(i => i.Translation)
                .NotEmpty().WithMessage("Перевод обязателен.")
                .MaximumLength(500).WithMessage("Перевод не может быть длиннее 500 символов.");

            // Новый формат: оригинальное предложение делится на слова автоматически.
            item.RuleFor(i => i.Original)
                .NotEmpty().WithMessage("Оригинальное предложение обязательно.")
                .MaximumLength(MaxOriginalLength)
                .WithMessage($"Оригинальное предложение не может быть длиннее {MaxOriginalLength} символов.")
                .When(i => i.Words is null);

            item.RuleFor(i => i)
                .Must(i => SplitWords(i.Original).Count > 0)
                .WithName("Original")
                .WithMessage("Оригинальное предложение должно содержать хотя бы одно слово.")
                .When(i => i.Words is null && !string.IsNullOrWhiteSpace(i.Original));

            item.RuleFor(i => i)
                .Must(i => SplitWords(i.Original).All(w => w.Length <= 100))
                .WithName("Original")
                .WithMessage("Слово не может быть длиннее 100 символов.")
                .When(i => i.Words is null && !string.IsNullOrWhiteSpace(i.Original));

            item.RuleFor(i => i)
                .Must(i => SplitWords(i.Original).Count + (i.ExtraWords?.Count ?? 0) <= MaxWordsPerItem)
                .WithName("ExtraWords")
                .WithMessage($"В предложении не может быть больше {MaxWordsPerItem} слов.")
                .When(i => i.Words is null);

            item.RuleForEach(i => i.ExtraWords)
                .NotEmpty().WithMessage("Лишнее слово не может быть пустым.")
                .MaximumLength(100).WithMessage("Слово не может быть длиннее 100 символов.")
                .When(i => i.ExtraWords is not null);

            // Старый формат слов: оставлен для обратной совместимости.
            item.RuleFor(i => i.Words)
                .NotEmpty().WithMessage("Добавьте хотя бы одно слово.")
                .Must(words => words!.Count <= MaxWordsPerItem)
                .WithMessage($"В предложении не может быть больше {MaxWordsPerItem} слов.")
                .When(i => i.Words is not null);

            item.RuleFor(i => i)
                .Must(i => HasContiguousAnswerPositions(i.Words))
                .WithName("Words")
                .WithMessage("Правильные позиции слов должны идти от 1 без пропусков и повторов, минимум одно слово.")
                .When(i => i.Words is not null);

            item.RuleForEach(i => i.Words).ChildRules(word =>
            {
                word.RuleFor(w => w.Word)
                    .NotEmpty().WithMessage("Слово не может быть пустым.")
                    .MaximumLength(100).WithMessage("Слово не может быть длиннее 100 символов.");

                word.RuleFor(w => w.AnswerPosition)
                    .GreaterThan(0).WithMessage("Позиция ответа должна быть положительной.")
                    .When(w => w.AnswerPosition.HasValue);
            });
        });
    }

    private static List<string> SplitWords(string? text) =>
        (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).ToList();

    private static bool HasContiguousAnswerPositions(List<CreateSentenceBuildWordRequest>? words)
    {
        var positions = (words ?? new List<CreateSentenceBuildWordRequest>())
            .Where(w => w.AnswerPosition.HasValue)
            .Select(w => w.AnswerPosition!.Value)
            .OrderBy(p => p)
            .ToList();

        if (positions.Count == 0)
        {
            return false;
        }

        return positions.SequenceEqual(Enumerable.Range(1, positions.Count));
    }
}
