using System.Globalization;
using Microsoft.Maui.Storage;
using TutorPupil.Client.Localization;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui.Services;

/// <summary>Хранит выбранный язык интерфейса и синхронизирует его с профилем.</summary>
public static class LanguageManager
{
    private const string PreferenceKey = "ui.language";

    public static string CurrentLanguage => I18n.CurrentLanguage;

    /// <summary>Применяет сохранённый язык или язык устройства, если сохранённого нет.</summary>
    public static void Initialize()
    {
        var saved = Preferences.Default.Get(PreferenceKey, string.Empty);
        if (string.IsNullOrWhiteSpace(saved))
        {
            var device = $"{CultureInfo.InstalledUICulture.Name},{CultureInfo.CurrentUICulture.Name},{CultureInfo.CurrentCulture.Name}";
            saved = I18n.DetectFromLocale(device);
            Preferences.Default.Set(PreferenceKey, saved);
        }

        I18n.SetLanguage(saved);
    }

    /// <summary>Сохраняет язык локально и сразу применяет его в текущем процессе.</summary>
    public static void ApplyLocal(string? code)
    {
        var normalized = I18n.Normalize(code);
        I18n.SetLanguage(normalized);
        Preferences.Default.Set(PreferenceKey, normalized);
    }

    /// <summary>Применяет язык из профиля. Возвращает true, если язык изменился.</summary>
    public static bool ApplyFromProfile(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return false;
        }

        var normalized = I18n.Normalize(code);
        if (string.Equals(normalized, I18n.CurrentLanguage, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        ApplyLocal(normalized);
        return true;
    }

    /// <summary>
    /// Меняет язык. При <paramref name="syncProfile"/> сначала сохраняет его в профиле;
    /// при ошибке API локальный язык не меняется.
    /// </summary>
    public static async Task<bool> ChangeAsync(string? code, bool syncProfile)
    {
        var normalized = I18n.Normalize(code);
        if (string.Equals(normalized, I18n.CurrentLanguage, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (syncProfile)
        {
            var auth = MauiProgram.Services.GetRequiredService<AuthService>();
            if (auth.HasToken)
            {
                var result = await auth.UpdateLanguageAsync(normalized);
                if (!result.IsSuccess)
                {
                    return false;
                }
            }
        }

        ApplyLocal(normalized);
        return true;
    }
}
