using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace TutorPupil.Client.Localization;

/// <summary>Описание поддерживаемого языка интерфейса.</summary>
public sealed record UiLanguage(string Code, string NativeName);

/// <summary>
/// Единый локализатор Web и MAUI. Ключом может быть русский исходный текст
/// или смысловой ключ (например, для плюрализации). Новый язык добавляется
/// файлом <c>Strings/&lt;code&gt;.json</c> и строкой в <see cref="SupportedLanguages"/>.
/// </summary>
public static class I18n
{
    /// <summary>Ключ локального хранилища выбранного языка интерфейса в Web.</summary>
    public const string StorageKey = "tutorpupil_ui_language";

    public static IReadOnlyList<UiLanguage> SupportedLanguages { get; } = new[]
    {
        new UiLanguage("ru", "Русский"),
        new UiLanguage("en", "English")
    };

    private static readonly Dictionary<string, Dictionary<string, string>> Catalogs = LoadCatalogs();

    public static string CurrentLanguage { get; private set; } = "en";

    public static CultureInfo CurrentCulture => CultureInfo.GetCultureInfo(CurrentLanguage);

    public static event EventHandler? LanguageChanged;

    /// <summary>Нормализует код языка. Неподдерживаемый язык заменяется английским.</summary>
    public static string Normalize(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return "en";
        }

        var primary = code.Trim().Split('-', '_')[0].ToLowerInvariant();
        return SupportedLanguages.Any(l => l.Code == primary) ? primary : "en";
    }

    /// <summary>Определяет язык по строке браузера или устройства, иначе английский.</summary>
    public static string DetectFromLocale(string? locale)
    {
        if (string.IsNullOrWhiteSpace(locale))
        {
            return "en";
        }

        foreach (var part in locale.Split(','))
        {
            var primary = part.Split(';')[0].Trim().Split('-', '_')[0].ToLowerInvariant();
            if (SupportedLanguages.Any(l => l.Code == primary))
            {
                return primary;
            }
        }

        return "en";
    }

    public static void SetLanguage(string? code)
    {
        var normalized = Normalize(code);
        CurrentLanguage = normalized;
        var culture = CultureInfo.GetCultureInfo(normalized);
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        LanguageChanged?.Invoke(null, EventArgs.Empty);
    }

    public static string T(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return key;
        }

        if (Catalogs.TryGetValue(CurrentLanguage, out var catalog)
            && catalog.TryGetValue(key, out var translated))
        {
            return translated;
        }

        return key;
    }

    public static string Format(string key, params object?[] args)
    {
        var template = T(key);
        return args.Length == 0 ? template : string.Format(CurrentCulture, template, args);
    }

    /// <summary>
    /// Выбирает форму множественного числа. Для русского языка — one/few/many,
    /// для остальных — one/other.
    /// </summary>
    public static string Plural(int count, string oneKey, string fewKey, string manyKey, string otherKey)
    {
        var key = CurrentLanguage switch
        {
            "ru" => RussianPlural(count, oneKey, fewKey, manyKey),
            _ => count == 1 ? oneKey : otherKey
        };
        return Format(key, count);
    }

    private static string RussianPlural(int count, string oneKey, string fewKey, string manyKey)
    {
        var mod100 = Math.Abs(count) % 100;
        var mod10 = mod100 % 10;
        if (mod100 is >= 11 and <= 14)
        {
            return manyKey;
        }

        return mod10 switch
        {
            1 => oneKey,
            2 or 3 or 4 => fewKey,
            _ => manyKey
        };
    }

    private static Dictionary<string, Dictionary<string, string>> LoadCatalogs()
    {
        var catalogs = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        var assembly = Assembly.GetExecutingAssembly();
        foreach (var language in SupportedLanguages.Select(l => l.Code))
        {
            var resourceName = $"TutorPupil.Client.Localization.Strings.{language}.json";
            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream is null)
            {
                continue;
            }

            var catalog = JsonSerializer.Deserialize<Dictionary<string, string>>(stream) ?? new();
            catalogs[language] = catalog;
        }

        return catalogs;
    }
}
