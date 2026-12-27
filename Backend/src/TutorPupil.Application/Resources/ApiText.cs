using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace TutorPupil.Application.Resources;

/// <summary>Поддерживаемые языки интерфейса. Список расширяется вместе с файлами переводов клиента.</summary>
public static class UiLanguages
{
    public const string Russian = "ru";
    public const string English = "en";
    public const string Default = English;

    public static IReadOnlyList<string> Supported { get; } = new[] { Russian, English };

    public static bool IsSupported(string? code) =>
        !string.IsNullOrWhiteSpace(code)
        && Supported.Contains(code.Trim(), StringComparer.OrdinalIgnoreCase);

    public static string? Normalize(string? code) =>
        IsSupported(code) ? code!.Trim().ToLowerInvariant() : null;

    /// <summary>Выбирает ближайший поддерживаемый язык по культуре запроса, иначе английский.</summary>
    public static string FromCultureName(string? cultureName)
    {
        if (string.IsNullOrWhiteSpace(cultureName))
        {
            return Default;
        }

        var twoLetter = cultureName.Trim().Split('-', '_')[0].ToLowerInvariant();
        return Normalize(twoLetter) ?? Default;
    }

    public static string FromAcceptLanguage(string? header)
    {
        if (string.IsNullOrWhiteSpace(header))
        {
            return Default;
        }

        foreach (var part in header.Split(','))
        {
            var tag = part.Split(';')[0].Trim();
            var primary = tag.Split('-', '_')[0].ToLowerInvariant();
            if (IsSupported(primary))
            {
                return primary;
            }
        }

        return Default;
    }
}

/// <summary>
/// Перевод пользовательских сообщений API. Ключ — русский текст, поэтому
/// существующие сообщения остаются русскими в коде и получают перевод на выходе.
/// </summary>
public static class ApiText
{
    private static readonly Dictionary<string, string> English = LoadEnglish();

    private static readonly (Regex Pattern, string Replacement)[] Patterns =
    {
        (new Regex(@"^Учётная запись не привязана к преподавателю\.?$"), "The account is not linked to a tutor profile."),
        (new Regex(@"^Учётная запись не привязана к ученику\.?$"), "The account is not linked to a pupil profile."),
        (new Regex(@"^Репетитор с ID (\d+) не существует в системе\.$"), "Tutor with ID $1 does not exist."),
        (new Regex(@"^Упражнение с ID (\d+) не существует или принадлежит другому преподавателю\.$"), "Exercise with ID $1 does not exist or belongs to another tutor."),
        (new Regex(@"^Общедоступное упражнение с ID (\d+) не найдено\.$"), "Public exercise with ID $1 was not found."),
        (new Regex(@"^Словарная запись с ID (\d+) не найдена или недоступна\.$"), "Dictionary entry with ID $1 was not found or is unavailable."),
        (new Regex(@"^В упражнении не может быть больше (\d+) пар\.$"), "An exercise cannot have more than $1 pairs."),
        (new Regex(@"^В упражнении не может быть больше (\d+) предложений\.$"), "An exercise cannot have more than $1 sentences."),
        (new Regex(@"^В предложении не может быть больше (\d+) пропусков\.$"), "A sentence cannot have more than $1 blanks."),
        (new Regex(@"^В предложении не может быть больше (\d+) лишних слов\.$"), "A sentence cannot have more than $1 extra words."),
        (new Regex(@"^В предложении не может быть больше (\d+) слов\.$"), "A sentence cannot have more than $1 words."),
        (new Regex(@"^Количество пропусков (.+) в тексте должно совпадать с числом пропусков\.$"), "The number of $1 markers in the text must match the number of blanks."),
        (new Regex(@"^Оригинальное предложение не может быть длиннее (\d+) символов\.$"), "The original sentence cannot be longer than $1 characters."),
        (new Regex(@"^Обучение прекращено\. Причина: (.+)$"), "Lessons ended. Reason: $1.")
    };

    public static string Get(string? source)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            return source ?? string.Empty;
        }

        return Get(source, UiLanguages.FromCultureName(CultureInfo.CurrentUICulture.Name));
    }

    public static string Get(string source, string language)
    {
        if (!string.Equals(language, UiLanguages.English, StringComparison.OrdinalIgnoreCase))
        {
            return source;
        }

        if (English.TryGetValue(source, out var translated))
        {
            return translated;
        }

        foreach (var (pattern, replacement) in Patterns)
        {
            if (pattern.IsMatch(source))
            {
                return pattern.Replace(source, replacement);
            }
        }

        return source;
    }

    public static string FromHeader(string? source, string? acceptLanguage)
    {
        return Get(source ?? string.Empty, UiLanguages.FromAcceptLanguage(acceptLanguage));
    }

    private static Dictionary<string, string> LoadEnglish()
    {
        const string resourceName = "TutorPupil.Application.Resources.ApiText.en.json";
        using var stream = typeof(ApiText).Assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }

        return JsonSerializer.Deserialize<Dictionary<string, string>>(stream)
            ?? new Dictionary<string, string>(StringComparer.Ordinal);
    }
}
