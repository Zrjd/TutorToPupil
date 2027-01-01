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

        RuleFor(x => x.SourceLanguage)
            .Matches(LanguageCodeRules.Pattern).WithMessage(LanguageCodeRules.Message)
            .When(x => !string.IsNullOrWhiteSpace(x.SourceLanguage));

        RuleFor(x => x.TargetLanguage)
            .Matches(LanguageCodeRules.Pattern).WithMessage(LanguageCodeRules.Message)
            .When(x => !string.IsNullOrWhiteSpace(x.TargetLanguage));

        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("Добавьте хотя бы одну пару «слово — перевод».")
            .Must(items => items.Count <= MaxItems)
            .WithMessage($"В упражнении не может быть больше {MaxItems} пар.");

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.Word)
                .NotEmpty().WithMessage("Слово обязательно.")
                .MaximumLength(200).WithMessage("Слово не может быть длиннее 200 символов.")
                .When(i => i.DictionaryEntryId is null);

            item.RuleFor(i => i.Translations)
                .NotEmpty().WithMessage("Добавьте хотя бы один вариант перевода.")
                .Must(TranslationsRules.MaxCount).WithMessage($"Вариантов перевода не может быть больше {TranslationsRules.MaxVariants}.")
                .When(i => i.DictionaryEntryId is null);

            item.RuleForEach(i => i.Translations)
                .ChildRules(variant =>
                {
                    variant.RuleFor(v => v)
                        .NotEmpty().WithMessage("Вариант перевода не может быть пустым.")
                        .MaximumLength(200).WithMessage("Перевод не может быть длиннее 200 символов.");
                })
                .When(i => i.DictionaryEntryId is null);

            item.RuleFor(i => i.DictionaryEntryId)
                .GreaterThan(0).WithMessage("Идентификатор словарной записи должен быть положительным.")
                .When(i => i.DictionaryEntryId.HasValue);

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

            item.RuleFor(i => i)
                .Must(HaveNoManualFieldsWhenDictionaryLinked)
                .WithName("DictionaryEntryId")
                .WithMessage("Ссылка на словарную запись не сочетается с ручными полями слова, перевода и картинки.");
        });
    }

    private static bool HaveNoManualFieldsWhenDictionaryLinked(CreateVocabularyItemRequest item) =>
        item.DictionaryEntryId is null
        || (string.IsNullOrWhiteSpace(item.Word)
            && (item.Translations is null || item.Translations.Count == 0)
            && item.ImageMediaFileId is null
            && string.IsNullOrWhiteSpace(item.ExternalImageUrl));

    private static bool BeAbsoluteHttpUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
