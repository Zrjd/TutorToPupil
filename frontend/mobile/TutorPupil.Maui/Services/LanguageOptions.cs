using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.Services;

/// <summary>Справочник языков для выпадающих списков интерфейса.</summary>
internal static class LanguageOptions
{
    public sealed record Option(string Code, string Name)
    {
        public string DisplayName => $"{I18n.T(Name)} ({Code})";
    }

    public static IReadOnlyList<Option> All { get; } = new[]
    {
        new Option("ru", "Русский"),
        new Option("en", "Английский"),
        new Option("de", "Немецкий"),
        new Option("fr", "Французский"),
        new Option("es", "Испанский"),
        new Option("it", "Итальянский"),
        new Option("pt", "Португальский"),
        new Option("nl", "Нидерландский"),
        new Option("pl", "Польский"),
        new Option("cs", "Чешский"),
        new Option("sk", "Словацкий"),
        new Option("sv", "Шведский"),
        new Option("no", "Норвежский"),
        new Option("da", "Датский"),
        new Option("fi", "Финский"),
        new Option("tr", "Турецкий"),
        new Option("uk", "Украинский"),
        new Option("be", "Белорусский"),
        new Option("kk", "Казахский"),
        new Option("zh", "Китайский"),
        new Option("ja", "Японский"),
        new Option("ko", "Корейский"),
        new Option("ar", "Арабский"),
        new Option("he", "Иврит"),
        new Option("hi", "Хинди"),
        new Option("fa", "Персидский"),
        new Option("vi", "Вьетнамский"),
        new Option("th", "Тайский"),
        new Option("id", "Индонезийский"),
        new Option("el", "Греческий"),
        new Option("ro", "Румынский"),
        new Option("hu", "Венгерский"),
        new Option("bg", "Болгарский"),
        new Option("sr", "Сербский"),
        new Option("hr", "Хорватский"),
        new Option("lt", "Литовский"),
        new Option("lv", "Латышский"),
        new Option("et", "Эстонский"),
        new Option("ka", "Грузинский"),
        new Option("hy", "Армянский"),
        new Option("az", "Азербайджанский"),
        new Option("uz", "Узбекский")
    };

    /// <summary>Языки, доступные в редакторе словаря и готовых словарях.</summary>
    public static IReadOnlyList<Option> EnglishRussian { get; } = new[]
    {
        new Option("en", "Английский"),
        new Option("ru", "Русский")
    };

    public static bool IsKnown(string? code) =>
        !string.IsNullOrWhiteSpace(code)
        && All.Any(o => string.Equals(o.Code, code, StringComparison.OrdinalIgnoreCase));

    public static string DisplayFor(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return string.Empty;
        }

        var match = All.FirstOrDefault(o => string.Equals(o.Code, code, StringComparison.OrdinalIgnoreCase));
        return match is null ? code : match.DisplayName;
    }
}
