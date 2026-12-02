using FluentValidation;
using TutorPupil.Application.Requests;

namespace TutorPupil.Application.Validators;

public class CreateVocabularyExerciseRequestValidator : AbstractValidator<CreateVocabularyExerciseRequest>
{
    public const int MaxItems = 200;

    public CreateVocabularyExerciseRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Название упражнения обязательно.")
            .MaximumLength(200).WithMessage("Название не может быть длиннее 200 символов.");

        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("Добавьте хотя бы одну пару «слово — перевод».")
            .Must(items => items.Count <= MaxItems)
            .WithMessage($"В упражнении не может быть больше {MaxItems} пар.");

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.Word)
                .NotEmpty().WithMessage("Слово обязательно.")
                .MaximumLength(200).WithMessage("Слово не может быть длиннее 200 символов.");

            item.RuleFor(i => i.Translation)
                .NotEmpty().WithMessage("Перевод обязателен.")
                .MaximumLength(200).WithMessage("Перевод не может быть длиннее 200 символов.");

            item.RuleFor(i => i.ImageMediaFileId)
                .GreaterThan(0).WithMessage("Идентификатор картинки должен быть положительным.")
                .When(i => i.ImageMediaFileId.HasValue);

            item.RuleFor(i => i.ExternalImageUrl)
                .MaximumLength(500).WithMessage("Ссылка на картинку не может быть длиннее 500 символов.")
                .Must(BeAbsoluteHttpUrl).WithMessage("Ссылка на картинку должна быть абсолютным адресом http или https.")
                .When(i => !string.IsNullOrWhiteSpace(i.ExternalImageUrl));

            item.RuleFor(i => i)
                .Must(i => !(i.ImageMediaFileId.HasValue && !string.IsNullOrWhiteSpace(i.ExternalImageUrl)))
                .WithName("ImageSource")
                .WithMessage("Укажите только один источник картинки: загруженный файл или внешнюю ссылку.");
        });
    }

    private static bool BeAbsoluteHttpUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
