using FluentValidation;
using TutorPupil.Application.Requests;

namespace TutorPupil.Application.Validators;

public class CreateDictionaryEntryRequestValidator : AbstractValidator<CreateDictionaryEntryRequest>
{
    public CreateDictionaryEntryRequestValidator()
    {
        RuleFor(x => x.SourceLanguage)
            .NotEmpty().WithMessage("Код языка оригинала обязателен.")
            .Matches(LanguageCodeRules.Pattern).WithMessage(LanguageCodeRules.Message);

        RuleFor(x => x.TargetLanguage)
            .NotEmpty().WithMessage("Код языка перевода обязателен.")
            .Matches(LanguageCodeRules.Pattern).WithMessage(LanguageCodeRules.Message);

        RuleFor(x => x.Word)
            .NotEmpty().WithMessage("Слово обязательно.")
            .MaximumLength(200).WithMessage("Слово не может быть длиннее 200 символов.");

        RuleFor(x => x.Translations)
            .NotEmpty().WithMessage("Добавьте хотя бы один вариант перевода.")
            .Must(TranslationsRules.MaxCount).WithMessage($"Вариантов перевода не может быть больше {TranslationsRules.MaxVariants}.");

        RuleForEach(x => x.Translations).ChildRules(variant =>
        {
            variant.RuleFor(v => v)
                .NotEmpty().WithMessage("Вариант перевода не может быть пустым.")
                .MaximumLength(200).WithMessage("Перевод не может быть длиннее 200 символов.");
        });

        RuleFor(x => x.ImageMediaFileId)
            .GreaterThan(0).WithMessage("Идентификатор картинки должен быть положительным.")
            .When(x => x.ImageMediaFileId.HasValue);

        RuleFor(x => x.ExternalImageUrl)
            .MaximumLength(500).WithMessage("Ссылка на картинку не может быть длиннее 500 символов.")
            .Must(BeAbsoluteHttpUrl).WithMessage("Ссылка на картинку должна быть абсолютным адресом http или https.")
            .When(x => !string.IsNullOrWhiteSpace(x.ExternalImageUrl));

        RuleFor(x => x)
            .Must(x => !(x.ImageMediaFileId.HasValue && !string.IsNullOrWhiteSpace(x.ExternalImageUrl)))
            .WithName("ImageSource")
            .WithMessage("Укажите только один источник картинки: загруженный файл или внешнюю ссылку.");
    }

    private static bool BeAbsoluteHttpUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
